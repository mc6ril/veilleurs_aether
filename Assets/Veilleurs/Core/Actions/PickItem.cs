namespace Veilleurs.Core
{
    public sealed record PickItem(string PlayerId, string HeroId, string ItemId) : GameAction(PlayerId, HeroId);
}
