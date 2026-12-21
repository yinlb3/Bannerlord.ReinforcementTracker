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

        // Ids 500-502 sit above the vanilla range so the options screen never
        // mistakes these keys for one of its own entries. The context sizes
        // its internal slot array by gameKeysCount and indexes it with the
        // key id, so the count has to cover the highest id.
        private const int KeyId = 500;
        private const int PrevPageKeyValue = 501;
        private const int NextPageKeyValue = 502;

        public TrackerGameKeyContext()
            : base(CategoryId, NextPageKeyValue + 1,
                GameKeyContextType.AuxiliarySerializedAndShownInOptions)
        {
            RegisterGameKey(
                new GameKey(KeyId, ToggleKeyId, CategoryId, DefaultKey, CategoryId),
                true);
            RegisterGameKey(
                new GameKey(
                    PrevPageKeyValue,
                    PrevPageKeyId,
                    CategoryId,
                    DefaultPrevKey,
                    CategoryId),
                true);
            RegisterGameKey(
                new GameKey(
                    NextPageKeyValue,
                    NextPageKeyId,
                    CategoryId,
                    DefaultNextKey,
                    CategoryId),
                true);
        }
    }
}
