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
            BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;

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
        private static bool _scoreFailureLogged;

        private static FieldInfo _battleField;
        private static MethodInfo _scoreStrengthMethod;
        private static MethodInfo _joinThresholdMethod;
        private static MethodInfo _typeAllowedMethod;
        private static MethodInfo _balanceScoreMethod;
        private static MethodInfo _relationScoreMethod;
        private static MethodInfo _traitScoreMethod;
        private static MethodInfo _powerPenaltyMethod;
        private static FieldInfo _howmanyField;
        private static MethodInfo _isCandidateMethod;
        private static MethodInfo _getJoinableSideMethod;
        private static MethodInfo _isArrivedMethod;
        private static PropertyInfo _playerChanceProperty;
        private static PropertyInfo _enemyChanceProperty;
        private static PropertyInfo _searchRadiusProperty;
        private static PropertyInfo _debugModeProperty;
        private static object _settings;

        // The panel stays a plain overlay layer: paging is done with two
        // rebindable keys instead of taking mouse focus.
        private const int PageSize = 20;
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
                _vm.TitlePrefix = Texts.Header;
                _vm.FriendlyCount = string.Empty;
                _vm.TitleSeparator = string.Empty;
                _vm.EnemyCount = string.Empty;
                _vm.TitleSuffix = string.Empty;
                _vm.Footer = error;
                _vm.FooterLegend = string.Empty;
                _vm.PageText = string.Empty;
                _vm.IsEmpty = true;
                SyncRows(null, 0);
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
                _page = pageCount - 1;
            }

            if (_page >= pageCount)
            {
                _page = 0;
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

            int friendly = 0;
            int enemy = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                SideKind kind = rows[i].SideKind;
                if (kind == SideKind.Family || kind == SideKind.Friendly)
                {
                    friendly++;
                }
                else if (kind == SideKind.Enemy)
                {
                    enemy++;
                }
            }

            _vm.TitlePrefix = Texts.TitlePrefix;
            _vm.FriendlyCount = friendly.ToString();
            _vm.TitleSeparator = Texts.TitleSeparator;
            _vm.EnemyCount = enemy.ToString();
            _vm.TitleSuffix = Texts.TitleSuffix;
            _vm.Footer = Texts.ToggleHint(ToggleDisplay());
            _vm.FooterLegend = Texts.FooterLegend(limit);
            _vm.PageText = Texts.Page(_page + 1, pageCount);
            _vm.IsEmpty = rows.Count == 0;

            TrackerSettings settings = TrackerSettings.Current;
            _vm.ShowMembers = !TrackerSettings.IsHidden(settings.MembersMode);
            _vm.ShowDistance = !TrackerSettings.IsHidden(settings.DistanceMode);
            _vm.ShowTimer = !TrackerSettings.IsHidden(settings.TimerMode);
            _vm.ShowRate = !TrackerSettings.IsHidden(settings.RateMode);

            SyncRows(rows.GetRange(start, count), start);
        }

        private sealed class RowInfo
        {
            public MobileParty Party;
            public float SortKey;
            public string Name;
            public string Side;
            public string SideColor;
            public SideKind SideKind;
            public string Type;
            public string TypeColor;
            public int Members;
            public string MembersColor;
            public int Distance;
            public string DistanceColor;
            public string Timer;
            public float Seconds;
            public string TimerColor;
            public string Clan;
            public float Rate;
            public string RateColor;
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
            float searchRadius = SearchRadius();
            TrackerSettings settings = TrackerSettings.Current;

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
                    if (party == null || IsArrived(item) || !IsCandidate(party))
                    {
                        continue;
                    }

                    TypeKind typeKind = TypeOf(party);
                    if (!TypeAllowed(party, typeKind, settings))
                    {
                        continue;
                    }

                    object side = ReadRaw(t, item, "side");
                    object timer = ReadRaw(t, item, "timer");
                    if (!JoinSideMatches(party, side, battle))
                    {
                        continue;
                    }

                    string sideText;
                    string sideColor;
                    SideKind sideKind = SideOf(
                        party, side, battle, out sideText, out sideColor);
                    if (!SideAllowed(sideKind, settings))
                    {
                        continue;
                    }

                    total++;

                    float share = SideShare(party, side, battle);
                    float rate;
                    string rateColor;
                    Evaluate(party, side, battle, share, joinLimit,
                        out rate, out rateColor);

                    RowInfo row = new RowInfo();
                    row.Party = party;
                    float sortKey = TimerSortKey(timer);
                    row.SortKey = sortKey;
                    row.Name = party.Name.ToString();
                    row.Side = sideText;
                    row.SideColor = sideColor;
                    row.SideKind = sideKind;
                    row.Clan = ClanName(party);
                    row.Type = PartyTypeText(typeKind);
                    row.TypeColor = TypeColor(typeKind);
                    row.Members = ManCount(party);
                    row.MembersColor = MembersColor(row.Members);
                    row.Distance = PartyDistance(party);
                    row.DistanceColor = DistanceColor(
                        row.Distance, searchRadius);
                    row.Timer = TimerText(timer);
                    row.Seconds = sortKey;
                    row.TimerColor = TimerColor(sortKey);
                    row.Rate = rate;
                    row.RateColor = rateColor;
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
            float searchRadius = SearchRadius();
            bool membersGrade = TrackerSettings.IsGrade(settings.MembersMode);
            bool distanceGrade = TrackerSettings.IsGrade(settings.DistanceMode);
            bool timerGrade = TrackerSettings.IsGrade(settings.TimerMode);
            bool rateGrade = TrackerSettings.IsGrade(settings.RateMode);
            bool showMembers =
                !TrackerSettings.IsHidden(settings.MembersMode);
            bool showDistance =
                !TrackerSettings.IsHidden(settings.DistanceMode);
            bool showTimer =
                !TrackerSettings.IsHidden(settings.TimerMode);
            bool showRate =
                !TrackerSettings.IsHidden(settings.RateMode);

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
                item.TypeColor = row.TypeColor;
                item.MembersText = membersGrade
                    ? Texts.MembersGrade(row.Members)
                    : row.Members.ToString();
                item.MembersColor = row.MembersColor;
                item.DistanceText = row.Distance < 0
                    ? "--"
                    : distanceGrade
                        ? Texts.DistanceGrade(row.Distance, searchRadius)
                        : row.Distance.ToString();
                item.DistanceColor = row.DistanceColor;
                item.TimerText = timerGrade
                    ? Texts.TimerGrade(row.Seconds)
                    : row.Timer;
                item.TimerColor = row.TimerColor;
                item.RateText = row.Rate < 0f
                    ? "--"
                    : rateGrade
                        ? Texts.RateGrade(row.Rate)
                        : ((int)(row.Rate * 100f)).ToString() + "%";
                item.RateColor = row.RateColor;
                item.ShowMembers = showMembers;
                item.ShowDistance = showDistance;
                item.ShowTimer = showTimer;
                item.ShowRate = showRate;
            }
        }

        private enum TypeKind
        {
            Other,
            Lord,
            Patrol,
            Villager,
            Militia,
            Caravan,
            Bandit
        }

        private static TypeKind TypeOf(MobileParty party)
        {
            try
            {
                if (party.IsCaravan)
                {
                    return TypeKind.Caravan;
                }

                if (party.IsVillager)
                {
                    return TypeKind.Villager;
                }

                if (party.IsMilitia)
                {
                    return TypeKind.Militia;
                }

                if (party.IsLordParty)
                {
                    return TypeKind.Lord;
                }

                if (party.IsPatrolParty)
                {
                    return TypeKind.Patrol;
                }

                if (party.IsBanditBossParty || party.IsBandit)
                {
                    return TypeKind.Bandit;
                }
            }
            catch
            {
            }

            return TypeKind.Other;
        }

        private static string PartyTypeText(TypeKind kind)
        {
            switch (kind)
            {
                case TypeKind.Lord:
                    return Texts.PartyLord;
                case TypeKind.Patrol:
                    return Texts.PartyPatrol;
                case TypeKind.Villager:
                    return Texts.PartyVillager;
                case TypeKind.Militia:
                    return Texts.PartyMilitia;
                case TypeKind.Caravan:
                    return Texts.PartyCaravan;
                case TypeKind.Bandit:
                    return Texts.PartyBandit;
                default:
                    return Texts.PartyGeneric;
            }
        }

        private static bool TypeAllowed(
            MobileParty party,
            TypeKind kind,
            TrackerSettings settings)
        {
            if (!RsTypeAllowed(party))
            {
                return false;
            }

            switch (kind)
            {
                case TypeKind.Lord:
                    return settings.ShowLord;
                case TypeKind.Patrol:
                    return settings.ShowPatrol;
                case TypeKind.Villager:
                    return settings.ShowVillager;
                case TypeKind.Militia:
                    return settings.ShowMilitia;
                case TypeKind.Caravan:
                    return settings.ShowCaravan;
                case TypeKind.Bandit:
                    return settings.ShowBandit;
                default:
                    return settings.ShowOther;
            }
        }

        private static bool RsTypeAllowed(MobileParty party)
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

        private static bool SideAllowed(
            SideKind kind,
            TrackerSettings settings)
        {
            switch (kind)
            {
                case SideKind.Family:
                    return settings.ShowFamily;
                case SideKind.Friendly:
                    return settings.ShowFriendly;
                case SideKind.Enemy:
                    return settings.ShowEnemy;
                default:
                    return true;
            }
        }

        private static string DistanceColor(int distance, float radius)
        {
            if (distance < 0 || radius <= 0f)
            {
                return "#9AA0A6FF";
            }

            float ratio = distance / radius;
            if (ratio <= 1f / 3f)
            {
                return "#56CCF2FF";
            }

            if (ratio <= 2f / 3f)
            {
                return "#F2C94CFF";
            }

            return "#EB5757FF";
        }

        private static bool IsArrived(object item)
        {
            if (_isArrivedMethod == null && item != null)
            {
                _isArrivedMethod = item.GetType().GetMethod(
                    "IsArrived", All);
            }

            if (_isArrivedMethod == null)
            {
                return false;
            }

            try
            {
                return Convert.ToBoolean(
                    _isArrivedMethod.Invoke(item, null));
            }
            catch
            {
                return false;
            }
        }

        private static bool IsCandidate(MobileParty party)
        {
            if (_isCandidateMethod == null || _core == null)
            {
                return true;
            }

            try
            {
                return Convert.ToBoolean(
                    _isCandidateMethod.Invoke(
                        _core, new object[] { party }));
            }
            catch
            {
                return true;
            }
        }

        private static bool JoinSideMatches(
            MobileParty party,
            object side,
            MapEvent battle)
        {
            if (_getJoinableSideMethod == null ||
                battle == null ||
                side == null)
            {
                return true;
            }

            try
            {
                object joinable = _getJoinableSideMethod.Invoke(
                    null, new object[] { battle, party });
                return joinable != null &&
                    joinable.ToString() == side.ToString();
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

        private static string TypeColor(TypeKind kind)
        {
            switch (kind)
            {
                case TypeKind.Lord:
                    return "#E06C75FF";
                case TypeKind.Villager:
                    return "#98C379FF";
                case TypeKind.Caravan:
                    return "#E5C07BFF";
                case TypeKind.Patrol:
                    return "#61AFEFFF";
                case TypeKind.Bandit:
                    return "#C08552FF";
                case TypeKind.Militia:
                    return "#C678DDFF";
                default:
                    return "#56B6C2FF";
            }
        }

        private static string MembersColor(int members)
        {
            if (members >= 150)
            {
                return "#F2994AFF";
            }

            if (members >= 80)
            {
                return "#F2C94CFF";
            }

            return "#9AA0A6FF";
        }

        private static string TimerColor(float seconds)
        {
            if (seconds >= float.MaxValue)
            {
                return "#9AA0A6FF";
            }

            if (seconds <= 60f)
            {
                return "#EB5757FF";
            }

            if (seconds <= 180f)
            {
                return "#F2994AFF";
            }

            return "#9AA0A6FF";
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
            out float rate,
            out string color)
        {
            rate = -1f;
            color = "#9AA0A6FF";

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

            bool debug = DebugMode();
            float balanceWeight = debug ? 0.5f : 0.6f;
            float relationWeight = debug ? 0.4f : 0.3f;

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
                            party,
                            (short)(enemySide ? 1 : 0),
                            playerSide,
                            otherSide
                        }));
                trait = Convert.ToSingle(
                    _traitScoreMethod.Invoke(
                        null,
                        new object[]
                        {
                            party,
                            (short)(enemySide ? 1 : 0),
                            balance,
                            relation,
                            balanceWeight,
                            relationWeight
                        }));
                penalty = Convert.ToSingle(
                    _powerPenaltyMethod.Invoke(
                        null, new object[] { party, targetSide }));
            }
            catch (Exception ex)
            {
                if (!_scoreFailureLogged)
                {
                    _scoreFailureLogged = true;
                    Log.Error(ex);
                }
                return;
            }

            // Filter_2_Main uses 0.6/0.3 normally and 0.5/0.4 in debug mode;
            // the random term is random.Next(0, 11) / 100, so its mean is
            // 0.05 and its width is 0.10.
            const float RandomMean = 0.05f;
            const float RandomRange = 0.10f;

            float total = balance * balanceWeight +
                relation * relationWeight +
                RandomMean +
                trait;
            total = Clamp(total, 0f, 1f);
            float need = NeedScore(party, enemySide, penalty, battle);

            float chance = (total - RandomMean + RandomRange - need) /
                RandomRange;

            // A side over the balance limit is not released even if the
            // individual score passes, so show 0% in that case.
            if (share >= 0f && limit > 0f && share > limit)
            {
                chance = 0f;
                color = "#A93226FF";
            }
            else if (chance >= 0.70f)
            {
                color = "#27AE60FF";
            }
            else if (chance >= 0.40f)
            {
                color = "#F2C94CFF";
            }
            else
            {
                color = "#EB5757FF";
            }

            chance = Clamp(chance, 0f, 1f);
            rate = chance;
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

        private static float SearchRadius()
        {
            try
            {
                if (_searchRadiusProperty != null && _settings != null)
                {
                    return Convert.ToSingle(
                        _searchRadiusProperty.GetValue(_settings, null));
                }
            }
            catch
            {
            }

            return 50f;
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
            color = "#AAAAAAFF";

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
                color = "#4D96FFFF";
                return SideKind.Family;
            }

            if (friendly)
            {
                text = Texts.SideFriendly;
                color = "#6BCB77FF";
                return SideKind.Friendly;
            }

            text = Texts.SideEnemy;
            color = "#EF476FFF";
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
                    _isCandidateMethod = t.GetMethod(
                        "RS_IsCandidate", All) ??
                        coreType.GetMethod("RS_IsCandidate", All);

                    Type libraryType = coreType.Assembly.GetType(
                        "Reinforcement_System.RS_Library");
                    if (libraryType != null)
                    {
                        _getJoinableSideMethod = libraryType.GetMethod(
                            "GetJoinableSide", All);
                    }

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
                        _searchRadiusProperty = settingsType.GetProperty(
                            "ReinforcementSearchRadius", All);
                        _debugModeProperty = settingsType.GetProperty(
                            "EnableDebugMode", All);
                    }

                    Log.Info("RS_Core bound on " + t.Name);
                    Log.Info(
                        "score bindings: balance=" +
                        (_balanceScoreMethod != null) +
                        ", relation=" +
                        (_relationScoreMethod != null) +
                        ", trait=" +
                        (_traitScoreMethod != null) +
                        ", penalty=" +
                        (_powerPenaltyMethod != null));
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

            if (up && !_pageUpWasDown)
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
