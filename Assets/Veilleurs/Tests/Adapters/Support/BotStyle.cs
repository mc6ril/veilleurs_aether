namespace Veilleurs.Adapters.Tests
{
    public sealed record BotStyle(string Name, double IdleRate, int RetreatWillpower, bool UsesOvertime, int MinimumTeam, bool IsCurious = false);
}
