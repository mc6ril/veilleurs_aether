namespace Veilleurs.Core
{
    public sealed record GoldGiven(string HeroId, string ReceiverHeroId, int Amount) : Fact;
}
