namespace Veilleurs.Core
{
    public sealed record MoveHero(string PlayerId, string HeroId, string RegionId) : GameAction(PlayerId, HeroId);
}
