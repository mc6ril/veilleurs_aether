namespace Veilleurs.Core
{
    public sealed record ItemAppeared(string ItemId, string RegionId) : Fact;
}
