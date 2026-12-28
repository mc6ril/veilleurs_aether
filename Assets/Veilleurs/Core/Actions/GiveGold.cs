namespace Veilleurs.Core
{
    public sealed record GiveGold(string PlayerId, string HeroId, int Amount, string ReceiverHeroId) : GameAction(PlayerId, HeroId);
}
