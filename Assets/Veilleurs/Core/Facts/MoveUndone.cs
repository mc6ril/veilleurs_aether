namespace Veilleurs.Core
{
    public sealed record MoveUndone(string HeroId, string RegionId) : Fact;
}
