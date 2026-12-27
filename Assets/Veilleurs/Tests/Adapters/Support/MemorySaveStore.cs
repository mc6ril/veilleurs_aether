using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class MemorySaveStore : ISaveStore
    {
        public GameState State { get; set; }

        public bool Save(GameState state)
        {
            State = state;
            return true;
        }

        public LoadedSave Load()
        {
            return State == null ? new LoadedSave(LoadedSaveKind.Missing, null) : new LoadedSave(LoadedSaveKind.Found, State);
        }
    }
}
