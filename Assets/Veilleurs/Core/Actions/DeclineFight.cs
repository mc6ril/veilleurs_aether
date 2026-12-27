namespace Veilleurs.Core
{
    public sealed record DeclineFight(string PlayerId, string HeroId) : FightAnswer(PlayerId, HeroId);
}
