namespace Veilleurs.Core
{
    public sealed record ItemDelivered(string HeroId, string ItemId) : Fact;
}
