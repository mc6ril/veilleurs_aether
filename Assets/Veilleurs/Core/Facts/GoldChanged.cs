namespace Veilleurs.Core
{
    public sealed record GoldChanged(string HeroId, int Delta, int Gold) : Fact;
}
