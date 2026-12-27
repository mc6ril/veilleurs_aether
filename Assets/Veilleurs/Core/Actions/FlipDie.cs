namespace Veilleurs.Core
{
    public sealed record FlipDie(string PlayerId, string HeroId, string TargetHeroId, int DieIndex)
        : FightAnswer(PlayerId, HeroId);
}
