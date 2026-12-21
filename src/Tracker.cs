// Reinforcement Tracker - reads Reinforcement System data at runtime.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using MCM.Common;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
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

        // Distinguishes "RS is not loaded" from "RS is loaded but this
        // mission type does not run it" so the panel stays quiet in modes
        // where Reinforcement System never installs RS_Core.
        private static CoreStatus _coreStatus = CoreStatus.Missing;
        private static bool _coreBroken;
        private static Mission _mission;

        // One-shot diagnostics for the parties of each battle.
        private static bool _diagDone;

        private static FieldInfo _battleField;
        private static MethodInfo _scoreStrengthMethod;
        private static MethodInfo _isBalanceAllowedMethod;
        private static MethodInfo _balanceBeforeMethod;
        private static MethodInfo _isFieldMethod;
        private static MethodInfo _troopCapacityMethod;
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
        // Rebuild interval; also the time step handed to the rebuild so the
        // retry and strength timers advance at wall-clock speed.
        private const float RefreshInterval = 1f;
        private static int _page;
        private static bool _pageUpWasDown;
        private static bool _pageDownWasDown;
        private static GameKey _prevPageKey;
        private static GameKey _nextPageKey;

        private static Func<object, object> _timerGetter;
        private static FieldInfo _timerField;
        private static bool _timerProbed;

        // Rebuilding the table also refreshes the battle's strength table;
        // once a second is enough and keeps large battles smooth.
        private static float _strengthTimer;

        // False shows the compact list, true shows the full paged table.
        private static bool _expanded;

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

            if (!object.ReferenceEquals(mission, _mission) ||
                !object.ReferenceEquals(screen, _screen))
            {
                Teardown();
                _mission = mission;
                _screen = screen;
            }

            // The compact panel appears on its own in a battle; the toggle
            // key only flips between the compact list and the full table.
            if (_vm == null && _screen != null && !_panelUnavailable)
            {
                TrackerSettings auto = TrackerSettings.Current;
                if (auto.AutoShow)
                {
                    CreatePanel();
                    if (_vm != null)
                    {
                        _expanded = false;
                        _page = 0;
                        _refreshTimer = 0f;
                        // Refresh decides visibility: the panel stays hidden
                        // in missions where Reinforcement System does not run.
                        Refresh(mission, 0f);
                    }
                }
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
                    _refreshTimer = RefreshInterval;
                    Refresh(mission, RefreshInterval);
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

            // The first press shows the compact list; later presses flip
            // between compact and expanded.
            _expanded = _vm.IsVisible && !_expanded;
            _vm.IsVisible = true;
            _page = 0;
            _refreshTimer = 0f;
            Refresh(mission, 0f);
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
            string error;

            bool inactive;
            BuildRows(mission, dt, out rows, out error, out inactive);

            // RS is loaded but this mission type has no RS_Core (naval,
            // sally-out, custom battle, arena, conversations): stay quiet
            // instead of claiming it was not recognised.
            if (inactive)
            {
                _vm.IsVisible = false;
                return;
            }

            _vm.IsVisible = true;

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

            TrackerSettings settings = TrackerSettings.Current;
            bool compact = !_expanded;

            // Compact mode only shows parties that would join; when none do,
            // it falls back to the first rows so the panel is not blank.
            List<RowInfo> visible = rows;
            if (compact)
            {
                List<RowInfo> joining = new List<RowInfo>();
                for (int i = 0; i < rows.Count; i++)
                {
                    if (rows[i].State == ReinforceState.Yes)
                    {
                        joining.Add(rows[i]);
                    }
                }

                if (joining.Count > 0)
                {
                    visible = joining;
                }
            }

            int pageSize = compact
                ? Math.Max(1, settings.CompactRows)
                : PageSize;
            int pageCount = (visible.Count + pageSize - 1) / pageSize;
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

            int start = _page * pageSize;
            int count = visible.Count - start;
            if (count > pageSize)
            {
                count = pageSize;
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
            _vm.Footer = Texts.ToggleHint(
                ToggleDisplay(),
                KeyText(PrevPageKey()),
                KeyText(NextPageKey()));
            _vm.FooterLegend = Texts.FooterLegend(RsConstants.Extracted);
            _vm.Degraded = !RsConstants.Extracted;
            _vm.PageText = compact
                ? Texts.ExpandHint(ToggleDisplay())
                : Texts.Page(_page + 1, pageCount);
            _vm.IsEmpty = visible.Count == 0;

            _vm.ShowMembers = !TrackerSettings.IsHidden(settings.MembersMode);
            _vm.ShowDistance = !TrackerSettings.IsHidden(settings.DistanceMode);
            _vm.ShowTimer = !TrackerSettings.IsHidden(settings.TimerMode);
            _vm.ShowRate = settings.ShowState;
            ApplyPanelLayout();

            SyncRows(visible.GetRange(start, count), start);

            Log.Level = LogLevelValue(settings);
            if (Log.Level > 0 && !_diagDone && rows.Count > 0)
            {
                _diagDone = true;
                for (int i = 0; i < rows.Count; i++)
                {
                    string line = FormatDiag(rows[i], Log.Level);
                    if (line != null)
                    {
                        Log.Info(line);
                    }
                }
            }
        }

        private enum ReinforceState
        {
            Unknown,
            Yes,
            No
        }

        private sealed class Decision
        {
            public ReinforceState State;
            public bool Gate = true;
            public bool Score;
            public bool Exempt;
            public float ExemptNeeded;
            public float Balance;
            public float Relation;
            public float Trait;
            public float Total;
            public float Need;
            public float Count;
            public int Howmany;
            public int ArmyBonus;
            public float HealthyBonus;
            public float Penalty;
            public int Chance;
            public int Offset;
            public int Bias;
            public float WeightBalance;
            public float WeightRelation;
            public bool Debug;
            public float RsShare;
            public float SimShare;
            public bool First;
            public float Strength;
            public float Part;
        }

        private sealed class RowInfo
        {
            public Decision Diag;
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
            public BattleSideEnum SideEnum;
            public ReinforceState State;
            public string StateColor;
        }

        // Collects the rows for the panel. Failures come back as a message so
        // the player sees why the table is empty instead of a blank frame.
        private static void BuildRows(
            Mission mission,
            float dt,
            out List<RowInfo> rows,
            out string error,
            out bool inactive)
        {
            rows = new List<RowInfo>();
            error = null;

            inactive = false;

            CoreStatus status = EnsureCore(mission, dt);
            if (status == CoreStatus.Inactive)
            {
                inactive = true;
                return;
            }

            if (status != CoreStatus.Found)
            {
                error = status == CoreStatus.Broken
                    ? Texts.ReadFailed
                    : Texts.CoreNotFound;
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

            // Share is read from the battle's strength table. The game keeps
            // that table current on its own, so refreshing it once a second
            // is enough; doing it on every rebuild costs time in big battles.
            if (battle != null)
            {
                _strengthTimer -= dt;
                if (_strengthTimer <= 0f)
                {
                    _strengthTimer = 1f;
                    try
                    {
                        battle.RecalculateStrengthOfSides();
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex);
                    }
                }
            }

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

                    RowInfo row = new RowInfo();
                    row.Party = party;
                    float sortKey = TimerSortKey(timer);
                    row.SortKey = sortKey;
                    row.SideEnum = ToSideEnum(side, battle);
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

            Simulate(rows, battle);
        }

        // Gauntlet cannot convert a bound string to its alignment enums, so
        // the position and opacity are applied on the movie's root widget.
        private static void ApplyPanelLayout()
        {
            if (_layer == null)
            {
                return;
            }

            try
            {
                UIContext context = _layer.UIContext;
                if (context == null || context.Root == null)
                {
                    return;
                }

                Widget root = FindWidget(
                    context.Root, "ReinforcementTrackerPanel");
                if (root == null)
                {
                    return;
                }
                TrackerSettings settings = TrackerSettings.Current;
                string horizontal = settings.PanelHorizontal != null
                    ? settings.PanelHorizontal.SelectedValue
                    : "Right";
                string vertical = settings.PanelVertical != null
                    ? settings.PanelVertical.SelectedValue
                    : "Top";
                int x = Math.Max(0, settings.PanelOffsetX);
                int y = Math.Max(0, settings.PanelOffsetY);

                root.HorizontalAlignment = ToHorizontal(horizontal);
                root.VerticalAlignment = ToVertical(vertical);
                root.MarginLeft = horizontal == "Left" ? x : 0f;
                root.MarginRight = horizontal == "Right" ? x : 0f;
                root.MarginTop = vertical == "Top" ? y : 0f;
                root.MarginBottom = vertical == "Bottom" ? y : 0f;
                root.Color = new Color(
                    0f, 0f, 0f, Opacity(settings.PanelOpacityPercent));
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }

        private static Widget FindWidget(Widget parent, string id)
        {
            if (parent == null)
            {
                return null;
            }

            if (parent.Id == id)
            {
                return parent;
            }

            List<Widget> children = parent.Children;
            if (children == null)
            {
                return null;
            }

            for (int i = 0; i < children.Count; i++)
            {
                Widget found = FindWidget(children[i], id);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static HorizontalAlignment ToHorizontal(string value)
        {
            switch (value)
            {
                case "Left":
                    return HorizontalAlignment.Left;
                case "Center":
                    return HorizontalAlignment.Center;
                default:
                    return HorizontalAlignment.Right;
            }
        }

        private static VerticalAlignment ToVertical(string value)
        {
            switch (value)
            {
                case "Bottom":
                    return VerticalAlignment.Bottom;
                case "Center":
                    return VerticalAlignment.Center;
                default:
                    return VerticalAlignment.Top;
            }
        }

        private static float Opacity(int percent)
        {
            int value = Math.Max(0, Math.Min(100, percent));
            return value / 100f;
        }

        private static void SyncRows(
            List<RowInfo> rows,
            int start)
        {
            // One page at a time. Row view models are reused instead of being
            // recreated on every rebuild, which would make the table flicker
            // and churn the garbage collector.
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
            bool showMembers =
                !TrackerSettings.IsHidden(settings.MembersMode);
            bool showDistance =
                !TrackerSettings.IsHidden(settings.DistanceMode);
            bool showTimer =
                !TrackerSettings.IsHidden(settings.TimerMode);
            bool showState = settings.ShowState;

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
                item.RateText = StateText(row.State);
                item.RateColor = row.StateColor;
                item.ShowMembers = showMembers;
                item.ShowDistance = showDistance;
                item.ShowTimer = showTimer;
                item.ShowRate = showState;
            }
        }

        private static string StateText(ReinforceState state)
        {
            switch (state)
            {
                case ReinforceState.Yes:
                    return Texts.StateYes;
                case ReinforceState.No:
                    return Texts.StateNo;
                default:
                    return "--";
            }
        }

        private static int LogLevelValue(TrackerSettings settings)
        {
            if (settings.LogLevel == null)
            {
                return 0;
            }

            switch (settings.LogLevel.SelectedValue)
            {
                case "Brief":
                    return 1;
                case "Full":
                    return 2;
                default:
                    return 0;
            }
        }

        private static string FormatDiag(RowInfo row, int level)
        {
            Decision d = row.Diag;
            if (d == null)
            {
                return null;
            }

            string text = "diag " + row.Name +
                " side=" + row.SideEnum +
                " timer=" + row.Timer +
                " rsShare=" + F(d.RsShare) +
                " simShare=" + F(d.SimShare) +
                " first=" + d.First +
                " gate=" + (d.Gate ? "Yes" : "No") +
                " strength=" + F(d.Strength) +
                " part=" + F(d.Part) +
                " balance=" + F(d.Balance) +
                " relation=" + F(d.Relation) +
                " trait=" + F(d.Trait) +
                " w=" + F(d.WeightBalance) + "/" + F(d.WeightRelation) +
                " debug=" + d.Debug +
                " total=" + F(d.Total) +
                " howmany=" + d.Howmany +
                " army=" + d.ArmyBonus +
                " healthyBonus=" + F(d.HealthyBonus) +
                " penalty=" + F(d.Penalty) +
                " count=" + F(d.Count) +
                " chance=" + d.Chance +
                " offset=" + d.Offset +
                " bias=" + d.Bias +
                " need=" + F(d.Need) +
                " score=" + (d.Score ? "Yes" : "No") +
                " exempt=" + (d.Exempt ? "Yes" : "No") +
                " exemptNeed=" + F(d.ExemptNeeded) +
                " state=" + d.State;

            if (level >= 2)
            {
                text += " type=" + row.Type +
                    " distance=" + row.Distance +
                    " armyLeader=" + (row.Party.Army != null &&
                        row.Party.Army.LeaderParty == row.Party) +
                    " relationRaw=" + RelationRaw(row.Party) +
                    " traits=" + Traits(row.Party);
            }

            return text;
        }

        private static string F(float value)
        {
            return value.ToString("0.000");
        }

        private static string RelationRaw(MobileParty party)
        {
            try
            {
                Hero leader = party != null ? party.LeaderHero : null;
                MapEvent battle = PlayerEncounter.EncounteredBattle;
                if (leader == null || battle == null)
                {
                    return "-";
                }

                PartyBase own = battle.GetLeaderParty(battle.PlayerSide);
                PartyBase other = battle.GetLeaderParty(
                    battle.PlayerSide == BattleSideEnum.Attacker
                        ? BattleSideEnum.Defender
                        : BattleSideEnum.Attacker);
                int toOwn = own != null && own.LeaderHero != null
                    ? leader.GetRelation(own.LeaderHero)
                    : 0;
                int toOther = other != null && other.LeaderHero != null
                    ? leader.GetRelation(other.LeaderHero)
                    : 0;
                return toOwn + "/" + toOther;
            }
            catch
            {
                return "-";
            }
        }

        private static string Traits(MobileParty party)
        {
            try
            {
                Hero hero = party != null ? party.LeaderHero : null;
                if (hero == null)
                {
                    return "-";
                }

                return hero.GetTraitLevel(DefaultTraits.Valor) + "/" +
                    hero.GetTraitLevel(DefaultTraits.Mercy) + "/" +
                    hero.GetTraitLevel(DefaultTraits.Generosity) + "/" +
                    hero.GetTraitLevel(DefaultTraits.Calculating) + "/" +
                    hero.GetTraitLevel(DefaultTraits.Honor);
            }
            catch
            {
                return "-";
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

        // Walks the queue in arrival order and decides whether RS would let
        // each party join. A party that would join adds its strength to its
        // side, so later parties see the updated balance. Deaths are assumed
        // to be zero: strength only changes when a party is allowed in.
        private static void Simulate(List<RowInfo> rows, MapEvent battle)
        {
            if (battle == null || rows.Count == 0)
            {
                return;
            }

            float[] strengths = battle.StrengthOfSide;
            float totalStrength = 0f;
            if (strengths != null && strengths.Length >= 2)
            {
                totalStrength = strengths[0] + strengths[1];
            }

            // PowerBalanceInMission returns the attacker share; the scoring
            // table and the gate use different sources, so both are tracked.
            float attShare = AttackerShare();
            float[] mapShare = new float[2];
            if (strengths != null && strengths.Length >= 2 &&
                totalStrength > 0f)
            {
                mapShare[(int)BattleSideEnum.Defender] =
                    strengths[(int)BattleSideEnum.Defender] / totalStrength;
                mapShare[(int)BattleSideEnum.Attacker] =
                    strengths[(int)BattleSideEnum.Attacker] / totalStrength;
            }
            else
            {
                mapShare[0] = 0.5f;
                mapShare[1] = 0.5f;
            }

            short[] howmany = ReadHowmany();
            int[] count = new int[2];
            count[0] = howmany.Length > 0 ? howmany[0] : 0;
            count[1] = howmany.Length > 1 ? howmany[1] : 0;

            int healthy = HealthyMembers(battle);
            int capacity = TroopCapacity();
            bool[] first = new bool[2] { true, true };

            for (int i = 0; i < rows.Count; i++)
            {
                RowInfo row = rows[i];
                int index = (int)row.SideEnum;
                float strength = PartyStrength(row.Party, row.SideEnum);
                float part = totalStrength > 0f
                    ? strength / totalStrength
                    : 0f;

                float attAfter = index == (int)BattleSideEnum.Attacker
                    ? (attShare + part) / (1f + part)
                    : attShare / (1f + part);

                float mapSum = mapShare[0] + mapShare[1];
                float mapAfter = mapSum > 0f
                    ? (mapShare[index] + part) / (mapSum + part)
                    : 0.5f;

                Decision d = new Decision();
                d.RsShare = attShare;
                d.SimShare = mapAfter;
                d.First = first[index];
                d.Strength = strength;
                d.Part = part;

                ReinforceState state = Decide(
                    row.Party,
                    row.SideEnum,
                    battle,
                    attAfter,
                    mapAfter,
                    count[index],
                    healthy,
                    capacity,
                    first[index],
                    d);

                row.Diag = d;
                row.State = state;
                row.StateColor = state == ReinforceState.Yes
                    ? "#27AE60FF"
                    : state == ReinforceState.No
                        ? "#EB5757FF"
                        : "#9AA0A6FF";
                if (state == ReinforceState.Yes)
                {
                    attShare = attAfter;
                    mapShare[index] += part;
                    count[index]++;
                    first[index] = false;
                }
            }
        }

        // Reproduces RS_Score.Filter_2_Main for one party with the random
        // term replaced by its mean. The balance gate and every score come
        // from RS; only the literals fall back to RsConstants when the IL
        // scan failed.
        private static ReinforceState Decide(
            MobileParty party,
            BattleSideEnum side,
            MapEvent battle,
            float attAfter,
            float mapSideAfter,
            int howmany,
            int healthy,
            int capacity,
            bool first,
            Decision d)
        {
            d.State = ReinforceState.Unknown;
            if (party == null || battle == null)
            {
                return d.State;
            }

            if (_isBalanceAllowedMethod != null && _core != null)
            {
                bool allowed;
                try
                {
                    allowed = Convert.ToBoolean(
                        _isBalanceAllowedMethod.Invoke(
                            _core,
                            new object[] { side, attAfter, first }));
                }
                catch
                {
                    return d.State;
                }

                d.Gate = allowed;
                if (!allowed)
                {
                    d.State = ReinforceState.No;
                    return d.State;
                }
            }

            if (_balanceScoreMethod == null ||
                _relationScoreMethod == null ||
                _traitScoreMethod == null)
            {
                return d.State;
            }

            bool enemySide = side != battle.PlayerSide;
            int team = enemySide ? 1 : 0;
            BattleSideEnum playerSide = battle.PlayerSide;
            BattleSideEnum otherSide = playerSide == BattleSideEnum.Attacker
                ? BattleSideEnum.Defender
                : BattleSideEnum.Attacker;
            BattleSideEnum targetSide = enemySide ? otherSide : playerSide;
            bool debug = DebugMode();
            float balanceWeight = debug
                ? RsConstants.BalanceWeightDebug
                : RsConstants.BalanceWeight;
            float relationWeight = debug
                ? RsConstants.RelationWeightDebug
                : RsConstants.RelationWeight;

            float balance;
            float relation;
            float trait;
            float penalty;
            try
            {
                balance = mapSideAfter;
                if (balance > RsConstants.BalanceCap)
                {
                    balance = RsConstants.BalanceCap;
                }

                relation = Convert.ToSingle(
                    _relationScoreMethod.Invoke(
                        null,
                        new object[]
                        {
                            party,
                            (short)team,
                            playerSide,
                            otherSide
                        }));
                trait = Convert.ToSingle(
                    _traitScoreMethod.Invoke(
                        null,
                        new object[]
                        {
                            party,
                            (short)team,
                            balance,
                            relation,
                            balanceWeight,
                            relationWeight
                        }));
                penalty = _powerPenaltyMethod != null
                    ? Convert.ToSingle(_powerPenaltyMethod.Invoke(
                        null, new object[] { party, targetSide }))
                    : 0f;
            }
            catch (Exception ex)
            {
                if (!_scoreFailureLogged)
                {
                    _scoreFailureLogged = true;
                    Log.Error(ex);
                }

                return d.State;
            }

            d.Balance = balance;
            d.Relation = relation;
            d.Trait = trait;

            float total = balance * balanceWeight +
                relation * relationWeight +
                RsConstants.RandomMean +
                trait;
            total = Clamp(total, 0f, 1f);

            float count = howmany;
            int armyBonus = party.Army != null &&
                party.Army.LeaderParty == party
                ? RsConstants.ArmyBonus
                : 0;
            count += armyBonus;

            float healthyBonus = 0f;
            if (healthy > 0)
            {
                int baseCapacity = Math.Max(100, capacity);
                if (healthy > baseCapacity)
                {
                    healthyBonus = (healthy - baseCapacity) /
                        (baseCapacity * RsConstants.HealthyCoefficient);
                    count += healthyBonus;
                }
            }

            if (!party.IsBandit)
            {
                count += penalty;
            }

            int chance = Chance(enemySide);
            int offset = debug
                ? (enemySide ? RsConstants.EnemyBiasDebug
                             : RsConstants.PlayerBiasDebug)
                : (enemySide ? RsConstants.EnemyBiasNormal
                             : RsConstants.PlayerBiasNormal);
            int bias = chance - offset;
            bias = Math.Max(0, Math.Min(100, bias));
            float need = (100f + count - bias) / 100f;

            d.Total = total;
            d.Need = need;
            d.Count = count;
            d.Howmany = howmany;
            d.ArmyBonus = armyBonus;
            d.HealthyBonus = healthyBonus;
            d.Penalty = penalty;
            d.Chance = chance;
            d.Offset = offset;
            d.Bias = bias;
            d.WeightBalance = balanceWeight;
            d.WeightRelation = relationWeight;
            d.Debug = debug;

            d.Score = total > need;
            if (d.Score)
            {
                d.State = ReinforceState.Yes;
                return d.State;
            }

            float relationNeeded = IsField()
                ? RsConstants.ExemptThreshold
                : targetSide == BattleSideEnum.Defender
                    ? RsConstants.ExemptThreshold
                    : SameFaction(party, battle, targetSide)
                        ? RsConstants.SameFactionExempt
                        : RsConstants.ExemptThreshold;

            d.ExemptNeeded = relationNeeded;
            d.Exempt = relation >= relationNeeded;
            d.State = d.Exempt ? ReinforceState.Yes : ReinforceState.No;
            return d.State;
        }

        private static int TroopCapacity()
        {
            if (_troopCapacityMethod != null && _core != null)
            {
                try
                {
                    return Convert.ToInt32(
                        _troopCapacityMethod.Invoke(_core, null));
                }
                catch
                {
                }
            }

            return 100;
        }

        private static float AttackerShare()
        {
            if (_balanceBeforeMethod != null)
            {
                try
                {
                    return Convert.ToSingle(
                        _balanceBeforeMethod.Invoke(null, null));
                }
                catch
                {
                }
            }

            return 0.5f;
        }

        private static short[] ReadHowmany()
        {
            if (_howmanyField != null && _core != null)
            {
                try
                {
                    short[] howmany =
                        _howmanyField.GetValue(_core) as short[];
                    if (howmany != null)
                    {
                        return howmany;
                    }
                }
                catch
                {
                }
            }

            return new short[2];
        }

        private static float PartyStrength(
            MobileParty party,
            BattleSideEnum side)
        {
            if (_scoreStrengthMethod == null)
            {
                return 0f;
            }

            try
            {
                return Convert.ToSingle(
                    _scoreStrengthMethod.Invoke(
                        null, new object[] { party, side }));
            }
            catch
            {
                return 0f;
            }
        }

        private static bool IsField()
        {
            if (_isFieldMethod != null && _core != null)
            {
                try
                {
                    return Convert.ToBoolean(
                        _isFieldMethod.Invoke(_core, null));
                }
                catch
                {
                }
            }

            Mission mission = Mission.Current;
            return mission == null || !mission.IsSiegeBattle;
        }

        private static bool SameFaction(
            MobileParty party,
            MapEvent battle,
            BattleSideEnum side)
        {
            try
            {
                PartyBase leader = battle.GetLeaderParty(side);
                return leader != null &&
                    party.MapFaction != null &&
                    party.MapFaction == leader.MapFaction;
            }
            catch
            {
                return false;
            }
        }

        private static BattleSideEnum ToSideEnum(
            object side,
            MapEvent battle)
        {
            try
            {
                if (side != null)
                {
                    return (BattleSideEnum)side;
                }
            }
            catch
            {
            }

            return battle == null ||
                battle.PlayerSide == BattleSideEnum.Attacker
                ? BattleSideEnum.Defender
                : BattleSideEnum.Attacker;
        }

        // Summed once per rebuild instead of once per row; the number only
        // changes when parties join or leave the battle.
        private static int HealthyMembers(MapEvent battle)
        {
            if (battle == null)
            {
                return 0;
            }

            int healthy = 0;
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

            return healthy;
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
                if (text == null)
                {
                    return;
                }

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
            CoreStatus status = EnsureCore(mission, dt);
            if (status == CoreStatus.Inactive)
            {
                return null;
            }

            if (status != CoreStatus.Found)
            {
                return Texts.Header + "\n" + (status == CoreStatus.Broken
                    ? Texts.ReadFailed
                    : Texts.CoreNotFound);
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

            sb.Append(Texts.ToggleHint(
                ToggleDisplay(),
                KeyText(PrevPageKey()),
                KeyText(NextPageKey())));
            return sb.ToString();
        }

        private enum CoreStatus
        {
            Found,
            Inactive,
            Broken,
            Missing
        }

        // True when the Reinforcement System assembly is loaded, even if the
        // current mission has no RS_Core behaviour.
        private static bool IsRsLoaded()
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                if (assemblies[i].GetType(
                    "Reinforcement_System.RS_Core", false) != null)
                {
                    return true;
                }
            }

            return false;
        }

        private static CoreStatus EnsureCore(Mission mission, float dt)
        {
            if (_core != null && _partiesField != null)
            {
                return CoreStatus.Found;
            }

            _retryTimer -= dt;
            if (_retryTimer > 0f)
            {
                return _coreStatus;
            }

            _retryTimer = 2f;
            _coreBroken = false;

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

                        _coreBroken = true;
                        continue;
                    }

                    _core = behavior;
                    _partiesField = field;
                    _battleField = coreType.GetField("battle", All);
                    _howmanyField = coreType.GetField("howmany", All);

                    // The type filter and the field/siege split live on the
                    // instance type; the balance gate is on RS_Core itself.
                    _isBalanceAllowedMethod = coreType.GetMethod(
                        "RS_IsBalanceAllowed", All);
                    _isFieldMethod = t.GetMethod("RS_IsField", All) ??
                        coreType.GetMethod("RS_IsField", All);
                    _troopCapacityMethod = t.GetMethod(
                        "RS_TroopCapacityForScore", All) ??
                        coreType.GetMethod(
                            "RS_TroopCapacityForScore", All);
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
                        _balanceBeforeMethod = libraryType.GetMethod(
                            "PowerBalanceInMission", All);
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
                        RsConstants.Load(scoreType);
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
                    return CoreStatus.Found;
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }

            // RS is a hard dependency, so a missing assembly means it is not
            // loaded; an assembly without RS_Core here means this mission type
            // simply does not run it.
            _coreStatus = _coreBroken
                ? CoreStatus.Broken
                : (IsRsLoaded() ? CoreStatus.Inactive : CoreStatus.Missing);
            return _coreStatus;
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
            _mission = null;
            _core = null;
            _partiesField = null;
            _coreStatus = CoreStatus.Missing;
            _coreBroken = false;
            _retryTimer = 0f;
            _refreshTimer = 0f;
            _keyRetryTimer = 0f;
            _strengthTimer = 0f;
            // Let the next battle log score failures again instead of
            // inheriting the suppression from this one.
            _scoreFailureLogged = false;
            _diagDone = false;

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
