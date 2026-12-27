namespace Veilleurs.Adapters
{
    public interface IGameLauncher
    {
        string ChronicleId { get; }

        string Chapter { get; }

        string Title { get; }

        bool CanResume { get; }

        IGameScreen NewGame();

        IGameScreen Resume();
    }
}
