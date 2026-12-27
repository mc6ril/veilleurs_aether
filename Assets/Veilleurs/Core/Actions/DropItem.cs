namespace Veilleurs.Core
{
    public sealed record DropItem(string PlayerId, string HeroId, string ItemId) : GameAction(PlayerId, HeroId);
}
