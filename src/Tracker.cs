// Reinforcement Tracker - reads Reinforcement System data at runtime.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using TaleWorlds.CampaignSystem.Party;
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

            _vm.IsVisible = !_vm.IsVisible;

            if (_layer != null)
            {
                try
                {
                    _layer.IsFocusLayer = _vm.IsVisible;
                }
                catch
                {
                }
            }

            if (_vm.IsVisible)
            {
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

                // The table scrolls with the mouse wheel, which only reaches
                // the layer while it is the focus layer; the flag is cleared
                // again when the panel is hidden.
                try
                {
                    layer.IsFocusLayer = false;
                }
                catch
                {
                }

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
                _vm.IsEmpty = true;
                SyncRows(null);
                return;
            }

            _vm.Title = Texts.Title(total);
            _vm.Footer = Texts.ToggleHint(ToggleDisplay());
            _vm.IsEmpty = rows.Count == 0;

            TrackerSettings settings = TrackerSettings.Current;
            _vm.ShowType = settings.ShowType;
            _vm.ShowMembers = settings.ShowMembers;
            _vm.ShowDistance = settings.ShowDistance;
            _vm.ShowState = settings.ShowState;

            SyncRows(rows);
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
            public string State;
            public string StateColor;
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

            // Reinforcement System decides per side whether the queued parties
            // actually join, so the two later stages are the only way to tell
            // "will arrive" from "still a candidate".
            HashSet<MobileParty> inbound = new HashSet<MobileParty>();
            HashSet<MobileParty> spawning = new HashSet<MobileParty>();
            CollectParties("collectParties", inbound);
            CollectParties("reservedParties", spawning);

            try
            {
                foreach (object item in list)
                {
                    if (item == null)
                    {
                        continue;
                    }

                    total++;
                    Type t = item.GetType();
                    MobileParty party =
                        ReadRaw(t, item, "mobileParty") as MobileParty;
                    object side = ReadRaw(t, item, "side");
                    object timer = ReadRaw(t, item, "timer");

                    RowInfo row = new RowInfo();
                    row.Party = party;
                    row.SortKey = TimerSortKey(timer);
                    row.Name = party != null
                        ? party.Name.ToString()
                        : Texts.Unknown;
                    row.Side = Texts.Side(side);
                    row.SideColor = SideColor(side);
                    row.Type = PartyType(party);
                    row.Members = ManCount(party);
                    row.Distance = PartyDistance(party);
                    row.Timer = TimerText(timer);
                    ApplyState(row, party, inbound, spawning);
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

        private static void SyncRows(List<RowInfo> rows)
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
                item.Index = (i + 1).ToString();
                item.Side = row.Side;
                item.SideColor = row.SideColor;
                item.NameText = row.Name;
                item.TypeText = row.Type;
                item.MembersText = row.Members.ToString();
                item.DistanceText = row.Distance >= 0
                    ? row.Distance.ToString()
                    : "--";
                item.TimerText = row.Timer;
                item.StateText = row.State;
                item.StateColor = row.StateColor;
                item.ShowType = settings.ShowType;
                item.ShowMembers = settings.ShowMembers;
                item.ShowDistance = settings.ShowDistance;
                item.ShowState = settings.ShowState;
            }
        }

        private static void ApplyState(
            RowInfo row,
            MobileParty party,
            HashSet<MobileParty> inbound,
            HashSet<MobileParty> spawning)
        {
            if (party != null && spawning.Contains(party))
            {
                row.State = Texts.StateQueued;
                row.StateColor = "#FF6BCB77";
                return;
            }

            if (party != null && inbound.Contains(party))
            {
                row.State = Texts.StateCollected;
                row.StateColor = "#FFFFD166";
                return;
            }

            row.State = Texts.StateCandidate;
            row.StateColor = "#99FFFFFF";
        }

        private static string SideColor(object side)
        {
            string value = side != null ? side.ToString() : string.Empty;
            if (value == "Attacker")
            {
                return "#FFEF476F";
            }

            if (value == "Defender")
            {
                return "#FF4D96FF";
            }

            return "#FFAAAAAA";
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

                if (party.IsBanditBossParty)
                {
                    return Texts.PartyBanditBoss;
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
            GameKey key = ToggleKey();
            if (key != null)
            {
                try
                {
                    return key.ToString();
                }
                catch
                {
                }
            }

            return TrackerGameKeyContext.DefaultKey.ToString();
        }
    }
}
