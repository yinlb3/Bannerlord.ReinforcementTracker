// Reinforcement Tracker - reads Reinforcement System data at runtime.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View.Screens;
using TaleWorlds.ScreenSystem;

namespace Bannerlord.ReinforcementTracker
{
    internal static class Tracker
    {
        private const BindingFlags All =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static object _core;
        private static FieldInfo _partiesField;
        private static TrackerVM _vm;
        private static GauntletLayer _layer;
        private static MissionScreen _screen;
        private static bool _panelUnavailable;
        private static float _retryTimer;
        private static float _refreshTimer;
        private static bool _keyWasDown;
        private static GameKey _toggleKey;
        private static float _keyRetryTimer;
        private static bool _fieldMissingLogged;

        private static FieldInfo _battleField;
        private static MethodInfo _scoreStrengthMethod;
        private static MethodInfo _joinThresholdMethod;
        private static MethodInfo _typeAllowedMethod;
        private static MethodInfo _balanceScoreMethod;
        private static MethodInfo _relationScoreMethod;
        private static MethodInfo _traitScoreMethod;
        private static MethodInfo _powerPenaltyMethod;
        private static FieldInfo _howmanyField;
        private static PropertyInfo _playerChanceProperty;
        private static PropertyInfo _enemyChanceProperty;
        private static PropertyInfo _debugModeProperty;
        private static object _settings;

        // The panel stays a plain overlay layer: paging is done with two
        // rebindable keys instead of taking mouse focus.
        private const int PageSize = 18;
        private static int _page;
        private static bool _pageUpWasDown;
        private static bool _pageDownWasDown;
        private static GameKey _prevPageKey;
        private static GameKey _nextPageKey;

        private static Func<object, object> _timerGetter;
        private static FieldInfo _timerField;
        private static bool _timerProbed;

        public static void Tick(float dt)
        {
            Mission mission = Mission.Current;
            if (mission == null)
            {
                Teardown();
                _keyWasDown = false;
                return;
            }

            MissionScreen screen = null;
            try
            {
                screen = ScreenManager.TopScreen as MissionScreen;
            }
            catch
            {
                screen = null;
            }

            if (!object.ReferenceEquals(screen, _screen))
            {
                Teardown();
                _screen = screen;
            }

            // A failed key lookup is retried on a timer instead of being
            // disabled for the rest of the session.
            if (_keyRetryTimer > 0f)
            {
                _keyRetryTimer -= dt;
            }

            bool down = IsToggleDown();
            if (down && !_keyWasDown)
            {
                OnKeyPressed(mission);
            }

            _keyWasDown = down;

            if (_vm != null && _vm.IsVisible)
            {
                HandlePageKeys();

                _refreshTimer -= dt;
                if (_refreshTimer <= 0f)
                {
                    _refreshTimer = 0.25f;
                    Refresh(mission, dt);
                }
            }
        }

        // The toggle key comes from the game key category registered in
        // TrackerGameKeyContext, so a rebind done in Options > Keybindings
        // is picked up without touching the code.
        private static bool IsToggleDown()
        {
            return Input.IsKeyDown(ToggleInputKey());
        }

        private static GameKey ToggleKey()
        {
            if (_toggleKey != null)
            {
                return _toggleKey;
            }

            if (_keyRetryTimer > 0f)
            {
                return null;
            }

            _keyRetryTimer = 2f;

            try
            {
                GameKeyContext context = HotKeyManager.GetCategory(
                    TrackerGameKeyContext.CategoryId);
                MBReadOnlyList<GameKey> keys = context.RegisteredGameKeys;
                for (int i = 0; i < keys.Count; i++)
                {
                    GameKey key = keys[i];
                    if (key != null &&
                        key.StringId == TrackerGameKeyContext.ToggleKeyId)
                    {
                        _toggleKey = key;
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }

            return _toggleKey;
        }

        private static InputKey ToggleInputKey()
        {
            GameKey key = ToggleKey();
            if (key != null && key.KeyboardKey != null)
            {
                return key.KeyboardKey.InputKey;
            }

            return TrackerGameKeyContext.DefaultKey;
        }

        private static void OnKeyPressed(Mission mission)
        {
            if (_panelUnavailable)
            {
                ShowMessage(mission);
                return;
            }

            if (_vm == null)
            {
                CreatePanel();
            }

            if (_vm == null)
            {
                ShowMessage(mission);
                return;
            }

            bool visible = !_vm.IsVisible;
            _vm.IsVisible = visible;

            if (visible)
            {
                _page = 0;
                _refreshTimer = 0f;
                Refresh(mission, 0f);
            }
        }

        private static void CreatePanel()
        {
            if (_screen == null)
            {
                Log.Info("no MissionScreen yet");
                return;
            }

            try
            {
                TrackerVM vm = new TrackerVM();
                GauntletLayer layer = new GauntletLayer("ReinforcementTracker", 50);
                layer.LoadMovie("ReinforcementTracker", vm);

                _screen.AddLayer(layer);
                _vm = vm;
                _layer = layer;
                _refreshTimer = 0f;
                Log.Info("panel created");
            }
            catch (Exception ex)
            {
                Log.Error(ex);
                _panelUnavailable = true;
                _vm = null;
                _layer = null;
            }
        }

        private static void Refresh(Mission mission, float dt)
        {
            List<RowInfo> rows;
            int total;
            string error;
            BuildRows(mission, dt, out rows, out total, out error);

            if (error != null)
            {
                _vm.Title = Texts.Header;
                _vm.Footer = error;
                _vm.FooterLegend = string.Empty;
                _vm.PageText = string.Empty;
                _vm.IsEmpty = true;
                SyncRows(null, -1f, 0);
                return;
            }

            float limit = JoinThreshold();
            int pageCount = (rows.Count + PageSize - 1) / PageSize;
            if (pageCount < 1)
            {
                pageCount = 1;
            }

            if (_page < 0)
            {
                _page = 0;
            }

            if (_page >= pageCount)
            {
                _page = pageCount - 1;
            }

            int start = _page * PageSize;
            int count = rows.Count - start;
            if (count > PageSize)
            {
                count = PageSize;
            }

            if (count < 0)
            {
                count = 0;
            }

            _vm.Title = Texts.Title(total);
            _vm.Footer = Texts.ToggleHint(ToggleDisplay());
            _vm.FooterLegend = Texts.FooterLegend(limit);
            _vm.PageText = Texts.Page(_page + 1, pageCount);
            _vm.IsEmpty = rows.Count == 0;

            TrackerSettings settings = TrackerSettings.Current;
            _vm.ShowType = settings.ShowType;
            _vm.ShowMembers = settings.ShowMembers;
            _vm.ShowDistance = settings.ShowDistance;
            _vm.ShowShare = settings.ShowShare;
            _vm.ShowClan = settings.ShowClan;
            _vm.ShowVerdict = settings.ShowVerdict;

            SyncRows(rows.GetRange(start, count), limit, start);
        }

        private sealed class RowInfo
        {
            public MobileParty Party;
            public float SortKey;
            public string Name;
            public string Side;
            public string SideColor;
            public string Type;
            public int Members;
            public int Distance;
            public string Timer;
            public float Share;
            public string Clan;
            public string Verdict;
            public string VerdictColor;
        }

        // Collects the rows for the panel. Failures come back as a message so
        // the player sees why the table is empty instead of a blank frame.
        private static void BuildRows(
            Mission mission,
            float dt,
            out List<RowInfo> rows,
            out int total,
            out string error)
        {
            rows = new List<RowInfo>();
            total = 0;
            error = null;

            if (!EnsureCore(mission, dt))
            {
                error = Texts.CoreNotFound;
                return;
            }

            IList list;
            try
            {
                list = _partiesField.GetValue(_core) as IList;
            }
            catch
            {
                _core = null;
                _partiesField = null;
                _retryTimer = 0f;
                error = Texts.ReadFailed;
                return;
            }

            if (list == null)
            {
                error = Texts.NoList;
                return;
            }

            MapEvent battle = _battleField != null
                ? _battleField.GetValue(_core) as MapEvent
                : null;

            // Share is read from the battle's strength table, so refresh
            // that table once per rebuild instead of once per row.
            if (battle != null)
            {
                try
                {
                    battle.RecalculateStrengthOfSides();
                }
                catch (Exception ex)
                {
                    Log.Error(ex);
                }
            }

            float joinLimit = JoinThreshold();

            try
            {
                foreach (object item in list)
                {
                    if (item == null)
                    {
                        continue;
                    }

                    Type t = item.GetType();
                    MobileParty party =
                        ReadRaw(t, item, "mobileParty") as MobileParty;
                    if (party == null || !TypeAllowed(party))
                    {
                        continue;
                    }

                    object side = ReadRaw(t, item, "side");
                    object timer = ReadRaw(t, item, "timer");

                    total++;

                    string sideText;
                    string sideColor;
                    SideOf(party, side, battle, out sideText, out sideColor);

                    float share = SideShare(party, side, battle);
                    string verdictText;
                    string verdictColor;
                    Evaluate(party, side, battle, share, joinLimit,
                        out verdictText, out verdictColor);

                    RowInfo row = new RowInfo();
                    row.Party = party;
                    row.SortKey = TimerSortKey(timer);
                    row.Name = party.Name.ToString();
                    row.Side = sideText;
                    row.SideColor = sideColor;
                    row.Clan = ClanName(party);
                    row.Type = PartyType(party);
                    row.Members = ManCount(party);
                    row.Distance = PartyDistance(party);
                    row.Timer = TimerText(timer);
                    row.Share = share;
                    row.Verdict = verdictText;
                    row.VerdictColor = verdictColor;
                    rows.Add(row);
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }

            // Earliest arrival first, so the next party to show up is on top.
            rows.Sort(delegate(RowInfo a, RowInfo b)
            {
                return a.SortKey.CompareTo(b.SortKey);
            });
        }

        private static void SyncRows(
            List<RowInfo> rows,
            float limit,
            int start)
        {
            // The list scrolls, so every row is created; the panel never
            // silently drops candidates from the table.
            int count = rows == null ? 0 : rows.Count;

            // Reuse the existing row view models; recreating them every tick
            // would make the table flicker and churn the garbage collector.
            while (_vm.Rows.Count > count)
            {
                _vm.Rows.RemoveAt(_vm.Rows.Count - 1);
            }

            while (_vm.Rows.Count < count)
            {
                _vm.Rows.Add(new TrackerRowVM());
            }

            TrackerSettings settings = TrackerSettings.Current;
            for (int i = 0; i < count; i++)
            {
                RowInfo row = rows[i];
                TrackerRowVM item = _vm.Rows[i];
                item.Index = (start + i + 1).ToString();
                item.Side = row.Side;
                item.SideColor = row.SideColor;
                item.ClanText = row.Clan;
                item.NameText = row.Name;
                item.TypeText = row.Type;
                item.MembersText = row.Members.ToString();
                item.DistanceText = row.Distance >= 0
                    ? row.Distance.ToString()
                    : "--";
                item.TimerText = row.Timer;
                item.ShareText = row.Share >= 0f
                    ? ((int)(row.Share * 100f)).ToString() + "%"
                    : "--";
                item.ShareColor = ShareColor(row.Share, limit);
                item.VerdictText = row.Verdict;
                item.VerdictColor = row.VerdictColor;
                item.ShowType = settings.ShowType;
                item.ShowMembers = settings.ShowMembers;
                item.ShowDistance = settings.ShowDistance;
                item.ShowShare = settings.ShowShare;
                item.ShowClan = settings.ShowClan;
                item.ShowVerdict = settings.ShowVerdict;
            }
        }

        private static bool TypeAllowed(MobileParty party)
        {
            if (_typeAllowedMethod == null || _core == null)
            {
                return true;
            }

            try
            {
                return Convert.ToBoolean(
                    _typeAllowedMethod.Invoke(_core, new object[] { party }));
            }
            catch
            {
                return true;
            }
        }

        private static string ClanName(MobileParty party)
        {
            try
            {
                Clan clan = party.ActualClan;
                if (clan == null && party.LeaderHero != null)
                {
                    clan = party.LeaderHero.Clan;
                }

                if (clan == null && party.Owner != null)
                {
                    clan = party.Owner.Clan;
                }

                return clan != null ? clan.Name.ToString() : "--";
            }
            catch
            {
                return "--";
            }
        }

        // Ask Reinforcement System's own scoring methods instead of copying
        // its coefficients: balance, relation and traits come from RS_Score,
        // and the two bias values come from RS Settings.
        private static void Evaluate(
            MobileParty party,
            object side,
            MapEvent battle,
            float share,
            float limit,
            out string text,
            out string color)
        {
            text = Texts.VerdictUnknown;
            color = "#FFAAAAAA";

            if (party == null || side == null || battle == null ||
                _balanceScoreMethod == null ||
                _relationScoreMethod == null ||
                _traitScoreMethod == null)
            {
                return;
            }

            bool enemySide = side.ToString() != battle.PlayerSide.ToString();
            BattleSideEnum playerSide = battle.PlayerSide;
            BattleSideEnum otherSide = playerSide == BattleSideEnum.Attacker
                ? BattleSideEnum.Defender
                : BattleSideEnum.Attacker;
            BattleSideEnum targetSide = enemySide ? otherSide : playerSide;

            float balance;
            float relation;
            float trait;
            float penalty;
            try
            {
                balance = Convert.ToSingle(
                    _balanceScoreMethod.Invoke(
                        null, new object[] { party, targetSide }));
                relation = Convert.ToSingle(
                    _relationScoreMethod.Invoke(
                        null,
                        new object[]
                        {
                            party, enemySide, playerSide, otherSide
                        }));
                trait = Convert.ToSingle(
                    _traitScoreMethod.Invoke(
                        null,
                        new object[]
                        {
                            party, enemySide, balance, relation, 0.6f, 0.3f
                        }));
                penalty = Convert.ToSingle(
                    _powerPenaltyMethod.Invoke(
                        null, new object[] { party, targetSide }));
            }
            catch
            {
                return;
            }

            float total = balance * 0.6f + relation * 0.3f + 0.05f + trait;
            total = Clamp(total, 0f, 1f);
            float need = NeedScore(party, enemySide, penalty, battle);

            bool balanceOk = share >= 0f && limit > 0f && share <= limit;
            float diff = total - need;

            if (balanceOk && diff >= 0.10f)
            {
                text = Texts.VerdictHigh;
                color = "#FF5AD2C9";
            }
            else if (balanceOk && diff >= 0f)
            {
                text = Texts.VerdictLikely;
                color = "#FFB8E986";
            }
            else if (diff >= -0.10f || relation >= 0.5f)
            {
                text = Texts.VerdictMaybe;
                color = "#FFFFC857";
            }
            else
            {
                text = Texts.VerdictUnlikely;
                color = "#FFB05A5A";
            }
        }

        private static float NeedScore(
            MobileParty party,
            bool enemySide,
            float penalty,
            MapEvent battle)
        {
            float count = 0f;
            if (_howmanyField != null && _core != null)
            {
                try
                {
                    short[] howmany = _howmanyField.GetValue(_core)
                        as short[];
                    if (howmany != null && howmany.Length >= 2)
                    {
                        count = enemySide ? howmany[1] : howmany[0];
                    }
                }
                catch
                {
                }
            }

            if (party.Army != null && party.Army.LeaderParty == party)
            {
                count += 5f;
            }

            int healthy = 0;
            if (battle != null)
            {
                try
                {
                    foreach (PartyBase entry in battle.InvolvedParties)
                    {
                        healthy += entry.NumberOfHealthyMembers;
                    }
                }
                catch
                {
                }
            }

            if (healthy > 100)
            {
                count += (healthy - 100) / (100f * 0.15f);
            }

            if (!party.IsBandit)
            {
                count += penalty;
            }

            int bias = Chance(enemySide);
            bool debug = DebugMode();
            if (enemySide)
            {
                bias -= debug ? 0 : 5;
            }
            else
            {
                bias -= debug ? 5 : 10;
            }

            bias = Math.Max(0, Math.Min(100, bias));
            return (100f + count - bias) / 100f;
        }

        private static int Chance(bool enemySide)
        {
            try
            {
                PropertyInfo property = enemySide
                    ? _enemyChanceProperty
                    : _playerChanceProperty;
                if (property != null && _settings != null)
                {
                    return Convert.ToInt32(
                        property.GetValue(_settings, null));
                }
            }
            catch
            {
            }

            return 50;
        }

        private static bool DebugMode()
        {
            try
            {
                if (_debugModeProperty != null && _settings != null)
                {
                    return Convert.ToBoolean(
                        _debugModeProperty.GetValue(_settings, null));
                }
            }
            catch
            {
            }

            return false;
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min)
            {
                return min;
            }

            if (value > max)
            {
                return max;
            }

            return value;
        }

        private enum SideKind
        {
            Unknown,
            Family,
            Friendly,
            Enemy
        }

        // The panel is written from the player's point of view: the player's
        // own clan comes first, then the other parties on the same battle
        // side, and finally the opposing side. Reinforcement System itself
        // only stores Attacker/Defender, which means little in a fight the
        // player joined halfway through.
        private static SideKind SideOf(
            MobileParty party,
            object side,
            MapEvent battle,
            out string text,
            out string color)
        {
            text = Texts.Unknown;
            color = "#FFAAAAAA";

            if (party == null)
            {
                return SideKind.Unknown;
            }

            bool friendly;
            if (battle != null && side != null)
            {
                friendly = side.ToString() == battle.PlayerSide.ToString();
            }
            else
            {
                friendly = Hero.MainHero != null &&
                    party.MapFaction == Hero.MainHero.MapFaction;
            }

            Clan clan = Clan.PlayerClan;
            bool family = clan != null &&
                (party.ActualClan == clan ||
                 (party.LeaderHero != null &&
                  party.LeaderHero.Clan == clan) ||
                 (party.Owner != null && party.Owner.Clan == clan));

            if (family)
            {
                text = Texts.SideFamily;
                color = "#FF4D96FF";
                return SideKind.Family;
            }

            if (friendly)
            {
                text = Texts.SideFriendly;
                color = "#FF6BCB77";
                return SideKind.Friendly;
            }

            text = Texts.SideEnemy;
            color = "#FFEF476F";
            return SideKind.Enemy;
        }

        // Share of the battle strength the party's own side would hold after
        // the party joined. Reinforcement System only lets a side receive
        // reinforcements while it stays below a threshold (RS_Calculate_Join),
        // so this value is the number the player can actually reason about.
        private static float SideShare(
            MobileParty party,
            object side,
            MapEvent battle)
        {
            if (party == null || side == null || battle == null ||
                _scoreStrengthMethod == null)
            {
                return -1f;
            }

            float strength;
            try
            {
                strength = Convert.ToSingle(
                    _scoreStrengthMethod.Invoke(
                        null, new object[] { party, side }));
            }
            catch
            {
                return -1f;
            }

            if (strength <= 0f)
            {
                return -1f;
            }

            float[] strengths = battle.StrengthOfSide;
            if (strengths == null || strengths.Length < 2)
            {
                return -1f;
            }

            bool attacker = side.ToString() == "Attacker";
            float attack = strengths[0];
            float defend = strengths[1];
            if (attacker)
            {
                attack += strength;
            }
            else
            {
                defend += strength;
            }

            float total = attack + defend;
            if (total <= 0f)
            {
                return -1f;
            }

            return (attacker ? attack : defend) / total;
        }

        private static float JoinThreshold()
        {
            if (_core == null || _joinThresholdMethod == null)
            {
                return -1f;
            }

            try
            {
                return Convert.ToSingle(
                    _joinThresholdMethod.Invoke(_core, null));
            }
            catch
            {
                return -1f;
            }
        }

        private static string ShareColor(float share, float limit)
        {
            if (share < 0f)
            {
                return "#88FFFFFF";
            }

            if (limit <= 0f)
            {
                return "#FFE9C46A";
            }

            return share <= limit ? "#FF5AD2C9" : "#FFFF8C69";
        }

        private static string PartyType(MobileParty party)
        {
            if (party == null)
            {
                return Texts.Unknown;
            }

            // MobileParty has no PartyType property; the kind is inferred from
            // the boolean flags it exposes.
            try
            {
                if (party.IsCaravan)
                {
                    return Texts.PartyCaravan;
                }

                if (party.IsVillager)
                {
                    return Texts.PartyVillager;
                }

                if (party.IsMilitia)
                {
                    return Texts.PartyMilitia;
                }

                if (party.IsLordParty)
                {
                    return Texts.PartyLord;
                }

                if (party.IsPatrolParty)
                {
                    return Texts.PartyPatrol;
                }

                if (party.IsBanditBossParty)
                {
                    return Texts.PartyBandit;
                }

                if (party.IsBandit)
                {
                    return Texts.PartyBandit;
                }

                return party.LeaderHero != null
                    ? Texts.PartyHero
                    : Texts.PartyGeneric;
            }
            catch
            {
                return Texts.Unknown;
            }
        }

        private static int ManCount(MobileParty party)
        {
            if (party == null)
            {
                return 0;
            }

            try
            {
                return party.MemberRoster != null
                    ? party.MemberRoster.TotalManCount
                    : 0;
            }
            catch
            {
                return 0;
            }
        }

        private static int PartyDistance(MobileParty party)
        {
            try
            {
                if (party == null || MobileParty.MainParty == null)
                {
                    return -1;
                }

                return (int)party.Position.Distance(
                    MobileParty.MainParty.Position);
            }
            catch
            {
                return -1;
            }
        }

        private static float TimerSortKey(object timer)
        {
            if (timer == null)
            {
                return float.MaxValue;
            }

            try
            {
                if (!_timerProbed)
                {
                    ProbeTimer(timer);
                }

                if (_timerGetter != null)
                {
                    return Convert.ToSingle(_timerGetter(timer));
                }

                if (_timerField != null)
                {
                    return Convert.ToSingle(_timerField.GetValue(timer));
                }
            }
            catch
            {
            }

            return float.MaxValue;
        }

        // collectParties / reservedParties live on RS_Core, while the bound
        // behaviour is a derived type, so the field is looked up on the base
        // chain.
        private static object ReadField(object instance, string name)
        {
            Type t = instance != null ? instance.GetType() : null;
            while (t != null)
            {
                FieldInfo field = t.GetField(name, All);
                if (field != null)
                {
                    try
                    {
                        return field.GetValue(instance);
                    }
                    catch
                    {
                        return null;
                    }
                }

                t = t.BaseType;
            }

            return null;
        }

        // Both stages are arrays of party containers indexed by side; the
        // contents are flattened so a party can be looked up by reference.
        private static void CollectParties(
            string name,
            HashSet<MobileParty> into)
        {
            IList outer = ReadField(_core, name) as IList;
            if (outer == null)
            {
                return;
            }

            for (int i = 0; i < outer.Count; i++)
            {
                IEnumerable inner = outer[i] as IEnumerable;
                if (inner == null)
                {
                    continue;
                }

                foreach (object entry in inner)
                {
                    MobileParty party = entry as MobileParty;
                    if (party != null)
                    {
                        into.Add(party);
                    }
                }
            }
        }

        private static void ShowMessage(Mission mission)
        {
            try
            {
                string text = BuildText(mission, 0f);
                string flat = text.Replace("\n", " | ");
                Log.Info("report: " + flat);
                InformationManager.DisplayMessage(
                    new InformationMessage(flat, new Color(1f, 0.9f, 0.6f)));
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }

        private static string BuildText(Mission mission, float dt)
        {
            if (!EnsureCore(mission, dt))
            {
                return Texts.Header + "\n" + Texts.CoreNotFound;
            }

            IList list;
            try
            {
                list = _partiesField.GetValue(_core) as IList;
            }
            catch
            {
                _core = null;
                _partiesField = null;
                _retryTimer = 0f;
                return Texts.Header + "\n" + Texts.ReadFailed;
            }

            if (list == null)
            {
                return Texts.Header + "\n" + Texts.NoList;
            }

            // The panel is tall enough for about twenty rows; keep it inside
            // the screen when a large battle produces many candidates.
            const int MaxRows = 20;

            StringBuilder body = new StringBuilder();
            int total = 0;
            int hidden = 0;
            try
            {
                foreach (object item in list)
                {
                    if (item == null)
                    {
                        continue;
                    }

                    total++;
                    if (total > MaxRows)
                    {
                        hidden++;
                        continue;
                    }

                    Type t = item.GetType();
                    MobileParty party =
                        ReadRaw(t, item, "mobileParty") as MobileParty;
                    object side = ReadRaw(t, item, "side");
                    object timer = ReadRaw(t, item, "timer");

                    body.Append(total).Append(". ");
                    body.Append(party != null
                        ? party.Name.ToString()
                        : Texts.Unknown);
                    body.Append("  [").Append(Texts.Side(side)).Append("]");
                    body.Append("  ");
                    body.Append(TimerText(timer));
                    body.Append("\n");
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }

            StringBuilder sb = new StringBuilder();
            sb.Append(Texts.Title(total)).Append("\n");
            sb.Append(body);

            if (total == 0)
            {
                sb.Append(Texts.NoCandidates).Append("\n");
            }
            else if (hidden > 0)
            {
                sb.Append(Texts.More(hidden)).Append("\n");
            }

            sb.Append(Texts.ToggleHint(ToggleDisplay()));
            return sb.ToString();
        }

        private static bool EnsureCore(Mission mission, float dt)
        {
            if (_core != null && _partiesField != null)
            {
                return true;
            }

            _retryTimer -= dt;
            if (_retryTimer > 0f)
            {
                return false;
            }

            _retryTimer = 2f;

            try
            {
                foreach (MissionBehavior behavior in mission.MissionBehaviors)
                {
                    if (behavior == null)
                    {
                        continue;
                    }

                    Type t = behavior.GetType();
                    Type coreType = FindCoreType(t);
                    if (coreType == null)
                    {
                        continue;
                    }

                    FieldInfo field = coreType.GetField("candidateParties", All);
                    if (field == null)
                    {
                        if (!_fieldMissingLogged)
                        {
                            _fieldMissingLogged = true;
                            Log.Info("RS_Core found without candidateParties");
                        }

                        continue;
                    }

                    _core = behavior;
                    _partiesField = field;
                    _battleField = coreType.GetField("battle", All);
                    _howmanyField = coreType.GetField("howmany", All);

                    // The threshold and type filter are abstract on RS_Core
                    // and implemented by the field/siege variants, so prefer
                    // the instance type's override.
                    _joinThresholdMethod = t.GetMethod(
                        "RS_GetJoinThreshold", All) ??
                        coreType.GetMethod("RS_GetJoinThreshold", All);
                    _typeAllowedMethod = t.GetMethod(
                        "RS_IsPartyTypeAllowed", All) ??
                        coreType.GetMethod("RS_IsPartyTypeAllowed", All);

                    Type scoreType = coreType.Assembly.GetType(
                        "Reinforcement_System.RS_Score");
                    if (scoreType != null)
                    {
                        _scoreStrengthMethod = scoreType.GetMethod(
                            "PartyStrength", All);
                        _balanceScoreMethod = scoreType.GetMethod(
                            "Calculate_BalanceScore", All);
                        _relationScoreMethod = scoreType.GetMethod(
                            "Calculate_RelationScore", All);
                        _traitScoreMethod = scoreType.GetMethod(
                            "Calculate_TraitScore", All);
                        _powerPenaltyMethod = scoreType.GetMethod(
                            "PowerPenalty", All);
                    }

                    Type settingsType = coreType.Assembly.GetType(
                        "Reinforcement_System.Settings");
                    if (settingsType != null)
                    {
                        PropertyInfo instance = settingsType.GetProperty(
                            "Instance", All);
                        if (instance != null)
                        {
                            try
                            {
                                _settings = instance.GetValue(null, null);
                            }
                            catch
                            {
                                _settings = null;
                            }
                        }

                        _playerChanceProperty = settingsType.GetProperty(
                            "PlayerReinforcementChance", All);
                        _enemyChanceProperty = settingsType.GetProperty(
                            "EnemyReinforcementChance", All);
                        _debugModeProperty = settingsType.GetProperty(
                            "EnableDebugMode", All);
                    }

                    Log.Info("RS_Core bound on " + t.Name);
                    return true;
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }

            return false;
        }

        private static object ReadRaw(Type t, object instance, string name)
        {
            FieldInfo field = t.GetField(name, All);
            if (field == null)
            {
                return null;
            }

            try
            {
                return field.GetValue(instance);
            }
            catch
            {
                return null;
            }
        }

        private static string TimerText(object timer)
        {
            if (timer == null)
            {
                return "--:--";
            }

            try
            {
                if (!_timerProbed)
                {
                    ProbeTimer(timer);
                }

                float seconds;
                if (_timerGetter != null)
                {
                    seconds = Convert.ToSingle(_timerGetter(timer));
                }
                else if (_timerField != null)
                {
                    seconds = Convert.ToSingle(_timerField.GetValue(timer));
                }
                else
                {
                    return "--:--";
                }

                if (seconds < 0f)
                {
                    seconds = 0f;
                }

                int minutes = (int)(seconds / 60f);
                int rest = (int)(seconds - minutes * 60f);
                return minutes.ToString("00") + ":" + rest.ToString("00");
            }
            catch
            {
                return "--:--";
            }
        }

        // Reinforcement System registers a derived mission logic per battle
        // type (RS_Core_Field, RS_Core_Siege) and candidateParties lives on
        // the RS_Core base class, so the base chain has to be searched.
        private static Type FindCoreType(Type type)
        {
            Type current = type;
            while (current != null)
            {
                if (current.FullName == "Reinforcement_System.RS_Core")
                {
                    return current;
                }

                current = current.BaseType;
            }

            return null;
        }

        // Builds an argument list for the timer method from the declared
        // defaults; returns null when a parameter has no usable default.
        private static object[] DefaultArgs(MethodInfo method)
        {
            ParameterInfo[] parameters = method.GetParameters();
            object[] args = new object[parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].ParameterType == typeof(bool))
                {
                    args[i] = false;
                    continue;
                }

                if (!parameters[i].HasDefaultValue)
                {
                    return null;
                }

                args[i] = parameters[i].DefaultValue;
            }

            return args;
        }

        private static void ProbeTimer(object timer)
        {
            _timerProbed = true;
            Type t = timer.GetType();

            // MissionTimer has no float property or field that holds the
            // remaining time; _duration alone never counts down. Its
            // GetRemainingTimeInSeconds method does, so try that first.
            MethodInfo remaining = t.GetMethod(
                "GetRemainingTimeInSeconds", All);
            if (remaining != null && remaining.ReturnType == typeof(float))
            {
                object[] args = DefaultArgs(remaining);
                if (args != null)
                {
                    MethodInfo remainingRef = remaining;
                    _timerGetter = delegate(object o)
                    {
                        return remainingRef.Invoke(o, args);
                    };
                    Log.Info("timer method GetRemainingTimeInSeconds");
                    return;
                }
            }

            string[] names = { "RemainingTime", "TimeLeft", "RemainTime", "TimeRemaining" };
            for (int i = 0; i < names.Length; i++)
            {
                if (TryBindTimerMember(t, names[i]))
                {
                    return;
                }
            }

            PropertyInfo[] props = t.GetProperties(All);
            for (int i = 0; i < props.Length; i++)
            {
                if (props[i].PropertyType != typeof(float))
                {
                    continue;
                }

                MethodInfo getter = props[i].GetGetMethod(true);
                if (getter == null)
                {
                    continue;
                }

                MethodInfo getterRef = getter;
                _timerGetter = delegate(object o) { return getterRef.Invoke(o, null); };
                Log.Info("timer fallback property " + props[i].Name);
                return;
            }

            FieldInfo[] fields = t.GetFields(All);
            for (int i = 0; i < fields.Length; i++)
            {
                if (fields[i].FieldType != typeof(float))
                {
                    continue;
                }

                _timerField = fields[i];
                Log.Info("timer fallback field " + fields[i].Name);
                return;
            }

            Log.Info("timer member not found on " + t.FullName);
        }

        private static bool TryBindTimerMember(Type t, string name)
        {
            PropertyInfo prop = t.GetProperty(name, All);
            if (prop != null && prop.PropertyType == typeof(float))
            {
                MethodInfo getter = prop.GetGetMethod(true);
                if (getter != null)
                {
                    MethodInfo getterRef = getter;
                    _timerGetter = delegate(object o) { return getterRef.Invoke(o, null); };
                    Log.Info("timer property " + name);
                    return true;
                }
            }

            FieldInfo field = t.GetField(name, All);
            if (field != null && field.FieldType == typeof(float))
            {
                _timerField = field;
                Log.Info("timer field " + name);
                return true;
            }

            return false;
        }

        // The panel does not take mouse focus, so paging is done with two
        // rebindable keys while the player keeps controlling the character.
        private static void HandlePageKeys()
        {
            bool up = Input.IsKeyDown(PrevPageKey());
            bool down = Input.IsKeyDown(NextPageKey());

            if (up && !_pageUpWasDown && _page > 0)
            {
                _page--;
                _refreshTimer = 0f;
            }

            if (down && !_pageDownWasDown)
            {
                _page++;
                _refreshTimer = 0f;
            }

            _pageUpWasDown = up;
            _pageDownWasDown = down;
        }

        private static InputKey PrevPageKey()
        {
            return PageKey(
                TrackerGameKeyContext.PrevPageKeyId,
                ref _prevPageKey,
                TrackerGameKeyContext.DefaultPrevKey);
        }

        private static InputKey NextPageKey()
        {
            return PageKey(
                TrackerGameKeyContext.NextPageKeyId,
                ref _nextPageKey,
                TrackerGameKeyContext.DefaultNextKey);
        }

        private static InputKey PageKey(
            string id,
            ref GameKey cache,
            InputKey fallback)
        {
            if (cache == null)
            {
                try
                {
                    GameKeyContext context = HotKeyManager.GetCategory(
                        TrackerGameKeyContext.CategoryId);
                    MBReadOnlyList<GameKey> keys = context.RegisteredGameKeys;
                    for (int i = 0; i < keys.Count; i++)
                    {
                        GameKey key = keys[i];
                        if (key != null && key.StringId == id)
                        {
                            cache = key;
                            break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(ex);
                }
            }

            if (cache != null && cache.KeyboardKey != null)
            {
                return cache.KeyboardKey.InputKey;
            }

            return fallback;
        }

        private static void Teardown()
        {
            if (_layer != null && _screen != null)
            {
                try
                {
                    _screen.RemoveLayer(_layer);
                }
                catch
                {
                }
            }

            _layer = null;
            _vm = null;
            _screen = null;
            _core = null;
            _partiesField = null;
            _retryTimer = 0f;
            _refreshTimer = 0f;
            _keyRetryTimer = 0f;

            // Give the panel another chance in the next mission even if the
            // prefab failed to load once.
            _panelUnavailable = false;
        }

        private static string ToggleDisplay()
        {
            return KeyText(ToggleInputKey());
        }

        // GameKey.ToString() returns the enum name (OpenBraces), which reads
        // like a code identifier in the footer; show the printed key instead.
        private static string KeyText(InputKey key)
        {
            switch (key)
            {
                case InputKey.OpenBraces:
                    return "[";
                case InputKey.CloseBraces:
                    return "]";
                case InputKey.Comma:
                    return ",";
                case InputKey.Period:
                    return ".";
                case InputKey.SemiColon:
                    return ";";
                case InputKey.Apostrophe:
                    return "'";
                case InputKey.Minus:
                    return "-";
                case InputKey.Equals:
                    return "=";
                case InputKey.Slash:
                    return "/";
                case InputKey.BackSlash:
                    return "\\";
                case InputKey.Space:
                    return "Space";
                case InputKey.PageUp:
                    return "PgUp";
                case InputKey.PageDown:
                    return "PgDn";
                default:
                    return key.ToString();
            }
        }
    }
}
