namespace Veilleurs.Core
{
    public sealed record EndDay(string PlayerId, string HeroId) : GameAction(PlayerId, HeroId);
}
