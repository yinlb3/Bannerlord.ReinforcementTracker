// Reinforcement Tracker - shows the key category in Options > Keybindings.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TaleWorlds.InputSystem;
using TaleWorlds.MountAndBlade.Options;

namespace Bannerlord.ReinforcementTracker
{
    // The options screen only lists categories returned by
    // OptionsProvider.GetGameKeyCategoriesList, so the custom category has
    // to be appended there or it would never render.
    internal static class KeybindPatch
    {
        private const string HarmonyId = "ReinforcementTracker.Keybinds";

        private static Harmony _harmony;

        public static void Apply()
        {
            if (_harmony != null)
            {
                return;
            }

            _harmony = new Harmony(HarmonyId);
            _harmony.PatchAll(typeof(KeybindPatch).Assembly);
        }

        [HarmonyPatch(typeof(OptionsProvider), "GetGameKeyCategoriesList",
            new Type[] { typeof(bool) })]
        [HarmonyPostfix]
        private static void AddCategory(ref IEnumerable<string> __result)
        {
            // Never advertise a category the key manager does not know,
            // otherwise opening the options screen throws.
            if (!IsCategoryRegistered())
            {
                return;
            }

            // The vanilla result is a lazy iterator and can only be walked
            // once, so materialise it before testing and extending it.
            List<string> categories = __result == null
                ? new List<string>()
                : __result.ToList();

            if (categories.Contains(TrackerGameKeyContext.CategoryId))
            {
                return;
            }

            categories.Add(TrackerGameKeyContext.CategoryId);
            __result = categories;
        }

        private static bool IsCategoryRegistered()
        {
            foreach (GameKeyContext context in HotKeyManager.GetAllCategories())
            {
                if (context.GameKeyCategoryId ==
                    TrackerGameKeyContext.CategoryId)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
