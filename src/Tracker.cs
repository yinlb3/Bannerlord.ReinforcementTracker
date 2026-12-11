// Reinforcement Tracker - reads Reinforcement System data at runtime.
using System;
using System.Collections;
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
                    _refreshTimer = 0.5f;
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
            string text = BuildText(mission, dt);
            if (_vm != null)
            {
                _vm.Text = text;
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
