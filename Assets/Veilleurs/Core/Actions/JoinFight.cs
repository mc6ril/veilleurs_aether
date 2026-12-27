namespace Veilleurs.Core
{
    public sealed record JoinFight(string PlayerId, string HeroId) : FightAnswer(PlayerId, HeroId);
}
