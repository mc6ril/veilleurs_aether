namespace Veilleurs.Core
{
    public sealed record StartFight(string PlayerId, string HeroId, string CreatureKey) : GameAction(PlayerId, HeroId);
}
