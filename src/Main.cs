// Reinforcement Tracker - entry point.
using System;
using System.IO;
using TaleWorlds.InputSystem;
using TaleWorlds.MountAndBlade;

namespace Bannerlord.ReinforcementTracker
{
    public class Main : MBSubModuleBase
    {
        protected override void OnSubModuleLoad()
        {
            RegisterKeybindings();
            Log.Info("submodule loaded");
        }

        private static void RegisterKeybindings()
        {
            try
            {
                HotKeyManager.RegisterContext(new TrackerGameKeyContext(), false);
                KeybindPatch.Apply();
                Log.Info("keybind category registered");
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }

        protected override void OnApplicationTick(float dt)
        {
            try
            {
                Tracker.Tick(dt);
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }
    }

    internal static class Log
    {
        private static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "ReinforcementTracker.log");

        private static int _errorCount;

        public static void Info(string message)
        {
            Write("I " + message);
        }

        public static void Error(Exception ex)
        {
            if (_errorCount > 30)
            {
                return;
            }

            _errorCount++;
            Write("E " + ex.GetType().Name + ": " + ex.Message);
        }

        private static void Write(string message)
        {
            try
            {
                File.AppendAllText(
                    FilePath,
                    DateTime.Now.ToString("HH:mm:ss") + " " + message + Environment.NewLine);
            }
            catch
            {
            }
        }
    }
}
