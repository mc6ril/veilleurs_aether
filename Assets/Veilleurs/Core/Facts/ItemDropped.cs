namespace Veilleurs.Core
{
    public sealed record ItemDropped(string HeroId, string ItemId) : Fact;
}
