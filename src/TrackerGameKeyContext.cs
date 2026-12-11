// Reinforcement Tracker - key binding category registered with the game.
using TaleWorlds.InputSystem;

namespace Bannerlord.ReinforcementTracker
{
    public class TrackerGameKeyContext : GameKeyContext
    {
        public const string CategoryId = "ReinforcementTracker";
        public const string ToggleKeyId = "TogglePanel";

        // ';' belongs to RTSCamera (SelectCharacter), so leave it alone.
        // '[' is not registered by vanilla or by any mod in this load
        // order; players can rebind it in Options > Keybindings.
        public const InputKey DefaultKey = InputKey.OpenBraces;

        // Id 500 sits above the vanilla range so the options screen never
        // mistakes this key for one of its own entries. The context sizes
        // its internal slot array by gameKeysCount and indexes it with the
        // key id, so the count has to cover the id.
        private const int KeyId = 500;

        public TrackerGameKeyContext()
            : base(CategoryId, KeyId + 1, GameKeyContextType.Default)
        {
            RegisterGameKey(
                new GameKey(KeyId, ToggleKeyId, CategoryId, DefaultKey, CategoryId),
                true);
        }
    }
}
