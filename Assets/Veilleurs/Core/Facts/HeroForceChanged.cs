namespace Veilleurs.Core
{
    public sealed record HeroForceChanged(string HeroId, int Delta, int Force) : Fact;
}
