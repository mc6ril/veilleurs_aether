namespace Veilleurs.Core
{
    public sealed record GiveItem(string PlayerId, string HeroId, string ItemId, string ReceiverHeroId) : GameAction(PlayerId, HeroId);
}
