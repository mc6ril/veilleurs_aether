using System.Linq;

namespace Veilleurs.Core
{
    internal sealed class CreatureMarch
    {
        private readonly GameContext _context;
        private readonly MarchPlanner _planner;
        private readonly Story _story;

        public CreatureMarch(GameContext context, Story story)
        {
            _context = context;
            _planner = new MarchPlanner(context.Definition);
            _story = story;
        }

        public void Advance()
        {
            foreach (CreatureState creature in _planner.InOrder(_context.State).TakeWhile(_ => !_context.IsOver))
            {
                Move(creature);
            }
        }

        private void Move(CreatureState creature)
        {
            string from = creature.RegionId;
            string target = _planner.NextRegion(_context.State, creature);
            if (target == _context.Chronicle.CitadelId)
            {
                _context.State.Creatures.Remove(creature);
                _context.Emit(new CreatureReachedCitadel(creature.Key));
                _story.CitadelReached(creature.Key);
                BreakShield();
                return;
            }

            creature.RegionId = target;
            _context.Emit(new CreatureMoved(creature.Key, from, target));
        }

        private void BreakShield()
        {
            if (_context.IsOver)
            {
                return;
            }

            if (_context.State.Shields == 0)
            {
                _context.State.Status = GameStatus.Lost;
                _context.Emit(new GameLost());
                return;
            }

            _context.State.Shields--;
            _context.Emit(new ShieldBroken(_context.State.Shields));
        }
    }
}
