namespace Veilleurs.Core
{
    public sealed record ItemReceived(string HeroId, string ItemId) : Fact;
}
