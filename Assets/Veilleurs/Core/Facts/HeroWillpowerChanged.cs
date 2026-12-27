namespace Veilleurs.Core
{
    public sealed record HeroWillpowerChanged(string HeroId, int Delta, int Willpower) : Fact;
}
