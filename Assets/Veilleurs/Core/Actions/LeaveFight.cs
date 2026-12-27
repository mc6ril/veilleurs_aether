namespace Veilleurs.Core
{
    public sealed record LeaveFight(string PlayerId, string HeroId) : FightAnswer(PlayerId, HeroId);
}
