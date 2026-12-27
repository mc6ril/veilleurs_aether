namespace Veilleurs.Core
{
    public interface ISaveStore
    {
        bool Save(GameState state);

        LoadedSave Load();
    }
}
