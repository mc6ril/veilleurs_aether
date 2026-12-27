namespace Veilleurs.Core
{
    public sealed record CyclesSpent(string HeroId, int Cycles, int Overtime) : Fact;
}
