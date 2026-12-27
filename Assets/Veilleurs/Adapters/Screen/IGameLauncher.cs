namespace Veilleurs.Adapters
{
    public interface IGameLauncher
    {
        string Title { get; }

        bool CanResume { get; }

        IGameScreen NewGame();

        IGameScreen Resume();
    }
}
