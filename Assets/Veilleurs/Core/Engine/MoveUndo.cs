using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    internal sealed class MoveUndo
    {
        private readonly GameContext _context;

        public MoveUndo(GameContext context)
        {
            _context = context;
        }

        private List<HeroState> Moves => _context.State.UndoableMoves;

        public void Remember(GameAction action, HeroState before, IReadOnlyList<Fact> facts)
        {
            if (action is UndoMove)
            {
                return;
            }

            if (action is MoveHero && facts.All(IsReversible))
            {
                Moves.Add(before);
                return;
            }

            Moves.Clear();
        }

        public Refusal Undo(string heroId)
        {
            HeroState before = Moves.LastOrDefault();
            if (before == null || before.Id != heroId)
            {
                return Refusal.NothingToUndo;
            }

            Moves.RemoveAt(Moves.Count - 1);
            _context.State.Heroes[_context.State.Heroes.FindIndex(hero => hero.Id == heroId)] = before;
            _context.Emit(new MoveUndone(heroId, before.RegionId));
            return Refusal.None;
        }

        private static bool IsReversible(Fact fact)
        {
            return fact is HeroMoved || fact is CyclesSpent || fact is HeroWillpowerChanged || fact is HeroDayEnded;
        }
    }
}
