namespace Veilleurs.Core
{
    public sealed record ContinueFight(string PlayerId, string HeroId) : FightAnswer(PlayerId, HeroId);
}
