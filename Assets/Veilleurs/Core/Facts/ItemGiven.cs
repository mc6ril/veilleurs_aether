namespace Veilleurs.Core
{
    public sealed record ItemGiven(string HeroId, string ReceiverHeroId, string ItemId) : Fact;
}
