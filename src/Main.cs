// Reinforcement Tracker - entry point.
using System;
using System.IO;
using TaleWorlds.InputSystem;
using TaleWorlds.MountAndBlade;

namespace Bannerlord.ReinforcementTracker
{
    public class Main : MBSubModuleBase
    {
        // HotKeyManager is not ready during OnSubModuleLoad, so the key
        // category is registered on the first application tick.
        private static bool _keysReady;

        protected override void OnSubModuleLoad()
        {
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
                _keysReady = false;
            }
        }

        protected override void OnApplicationTick(float dt)
        {
            try
            {
                if (!_keysReady)
                {
                    _keysReady = true;
                    RegisterKeybindings();
                }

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
        private static readonly string FilePath = BuildPath();

        // Mod logs live in Configs\ModLogs next to the other mods' logs,
        // one timestamped file per game start.
        private static string BuildPath()
        {
            string docs = Environment.GetFolderPath(
                Environment.SpecialFolder.MyDocuments);
            string dir = Path.Combine(
                docs,
                "Mount and Blade II Bannerlord",
                "Configs",
                "ModLogs");

            try
            {
                Directory.CreateDirectory(dir);
            }
            catch
            {
                dir = Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData);
            }

            return Path.Combine(
                dir,
                "ReinforcementTracker_" +
                DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".log");
        }

        public static int Level { get; set; }

        private static int _errorCount;

        public static void Info(string message)
        {
            Write("I " + message);
        }

        public static void Error(Exception ex)
        {
            if (_errorCount >= 30)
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
