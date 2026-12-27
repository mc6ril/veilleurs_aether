namespace Veilleurs.Core
{
    public sealed record UndoMove(string PlayerId, string HeroId) : GameAction(PlayerId, HeroId);
}
