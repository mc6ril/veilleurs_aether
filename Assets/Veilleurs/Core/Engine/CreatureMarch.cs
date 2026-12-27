using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    internal sealed class CreatureMarch
    {
        private readonly GameContext _context;
        private readonly RegionGraph _graph;
        private readonly RustClock _rust;
        private readonly Story _story;

        public CreatureMarch(GameContext context, RegionGraph graph, RustClock rust, Story story)
        {
            _context = context;
            _graph = graph;
            _rust = rust;
            _story = story;
        }

        public void Advance()
        {
            List<CreatureState> marching = _context.State.Creatures.Where(creature => !creature.Immobile)
                .OrderBy(creature => _context.DefinitionOf(creature).MoveOrder)
                .ThenBy(creature => PathOf(creature).Count)
                .ToList();
            foreach (CreatureState creature in marching.TakeWhile(_ => !_context.IsOver))
            {
                Move(creature);
            }
        }

        private void Move(CreatureState creature)
        {
            string from = creature.RegionId;
            string citadel = _context.Chronicle.CitadelId;
            string target = PathOf(creature).FirstOrDefault(region => region == citadel || !IsOccupied(region)) ?? citadel;
            if (target == citadel)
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

        private bool IsOccupied(string regionId)
        {
            return _context.State.Creatures.Exists(creature => creature.RegionId == regionId);
        }

        private IReadOnlyList<string> PathOf(CreatureState creature)
        {
            return _graph.ShortestPath(creature.RegionId, _context.Chronicle.CitadelId);
        }
    }
}
