// Reinforcement Tracker - key binding category registered with the game.
using TaleWorlds.InputSystem;

namespace Bannerlord.ReinforcementTracker
{
    public class TrackerGameKeyContext : GameKeyContext
    {
        public const string CategoryId = "ReinforcementTracker";
        public const string ToggleKeyId = "TogglePanel";
        public const string PrevPageKeyId = "PrevPage";
        public const string NextPageKeyId = "NextPage";

        // ';' belongs to RTSCamera (SelectCharacter), so leave it alone.
        // '[' is not registered by vanilla or by any mod in this load
        // order; players can rebind it in Options > Keybindings.
        public const InputKey DefaultKey = InputKey.OpenBraces;
        public const InputKey DefaultPrevKey = InputKey.PageUp;
        public const InputKey DefaultNextKey = InputKey.PageDown;

        public TrackerGameKeyContext()
            : base(CategoryId, 0,
                GameKeyContextType.AuxiliarySerializedAndShownInOptions)
        {
            // The options screen lists auxiliary contexts' HotKeys directly
            // (GameKeyGroups only renders keys whose category is on the
            // GetGameKeyCategoriesList allowlist).
            RegisterHotKey(
                new HotKey(ToggleKeyId, CategoryId, DefaultKey),
                true);
            RegisterHotKey(
                new HotKey(PrevPageKeyId, CategoryId, DefaultPrevKey),
                true);
            RegisterHotKey(
                new HotKey(NextPageKeyId, CategoryId, DefaultNextKey),
                true);
        }
    }
}
