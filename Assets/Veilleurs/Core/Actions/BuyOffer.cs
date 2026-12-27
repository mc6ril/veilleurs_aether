namespace Veilleurs.Core
{
    public sealed record BuyOffer(string PlayerId, string HeroId, string OfferId) : GameAction(PlayerId, HeroId);
}
