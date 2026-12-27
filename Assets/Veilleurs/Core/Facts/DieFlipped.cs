namespace Veilleurs.Core
{
    public sealed record DieFlipped(string HeroId, string TargetHeroId, int DieIndex, int Value) : Fact;
}
