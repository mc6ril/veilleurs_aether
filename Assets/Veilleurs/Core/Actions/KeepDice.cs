namespace Veilleurs.Core
{
    public sealed record KeepDice(string PlayerId, string HeroId) : FightAnswer(PlayerId, HeroId);
}
