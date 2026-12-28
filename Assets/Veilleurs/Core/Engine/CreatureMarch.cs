using System.Linq;

namespace Veilleurs.Core
{
    internal sealed class CreatureMarch
    {
        private readonly GameContext _context;
        private readonly MarchPlanner _planner;
        private readonly RustClock _rust;
        private readonly Story _story;

        public CreatureMarch(GameContext context, RustClock rust, Story story)
        {
            _context = context;
            _planner = new MarchPlanner(context.Definition);
            _rust = rust;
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
                _rust.Advance();
                return;
            }

            creature.RegionId = target;
            _context.Emit(new CreatureMoved(creature.Key, from, target));
        }
    }
}
