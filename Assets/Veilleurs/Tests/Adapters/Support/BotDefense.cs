using System.Collections.Generic;
using System.Linq;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class BotDefense
    {
        private const int NightsOfWarning = 4;

        private readonly GameDefinition _definition;
        private readonly RegionGraph _graph;
        private readonly MarchPlanner _marches;

        public BotDefense(GameDefinition definition)
        {
            _definition = definition;
            _graph = new RegionGraph(definition.Regions);
            _marches = new MarchPlanner(definition);
        }

        public string PostOf(GameState state, HeroState hero)
        {
            List<HeroState> available = state.Heroes.Where(candidate => !candidate.DayEnded).ToList();
            foreach (CreatureState creature in ToStop(state))
            {
                List<HeroState> team = available.OrderBy(candidate => Distance(candidate.RegionId, creature.RegionId)).Take(TeamFor(creature)).ToList();
                if (team.Contains(hero))
                {
                    return creature.RegionId;
                }

                available.RemoveAll(team.Contains);
            }

            return null;
        }

        private IEnumerable<CreatureState> ToStop(GameState state)
        {
            return _marches.Forecast(state).Where(march => march.Path.Count <= NightsOfWarning)
                .OrderByDescending(march => ForceOf(state, march))
                .Skip(state.Shields)
                .OrderBy(march => march.Path.Count)
                .Select(march => state.Creatures.Single(creature => creature.Key == march.CreatureKey));
        }

        private int ForceOf(GameState state, MarchForecast march)
        {
            CreatureState creature = state.Creatures.Single(candidate => candidate.Key == march.CreatureKey);
            return CreatureForce.Of(_definition.Creatures.Single(definition => definition.Id == creature.DefinitionId), creature);
        }

        private static int TeamFor(CreatureState creature)
        {
            return creature.DefinitionId == "rampant" ? 2 : 4;
        }

        private int Distance(string from, string to)
        {
            return from == to ? 0 : _graph.CheapestPath(from, to).Sum(_graph.EntryCost);
        }
    }
}
