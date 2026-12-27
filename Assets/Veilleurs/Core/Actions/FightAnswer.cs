namespace Veilleurs.Core
{
    public abstract record FightAnswer(string PlayerId, string HeroId) : GameAction(PlayerId, HeroId);
}
