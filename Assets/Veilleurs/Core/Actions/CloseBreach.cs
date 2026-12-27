namespace Veilleurs.Core
{
    public sealed record CloseBreach(string PlayerId, string HeroId) : GameAction(PlayerId, HeroId);
}
