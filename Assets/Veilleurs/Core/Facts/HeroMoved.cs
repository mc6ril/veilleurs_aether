namespace Veilleurs.Core
{
    public sealed record HeroMoved(string HeroId, string FromRegionId, string ToRegionId) : Fact;
}
