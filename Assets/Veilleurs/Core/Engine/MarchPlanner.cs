using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    public sealed class MarchPlanner
    {
        private readonly GameDefinition _definition;
        private readonly RegionGraph _graph;

        public MarchPlanner(GameDefinition definition)
        {
            _definition = definition;
            _graph = new RegionGraph(definition.Regions);
        }

        private string Citadel => _definition.Chronicle.CitadelId;

        public IReadOnlyList<CreatureState> InOrder(GameState state)
        {
            return state.Creatures.Where(creature => !creature.Immobile)
                .OrderBy(creature => _definition.Creatures.Single(definition => definition.Id == creature.DefinitionId).MoveOrder)
                .ThenBy(creature => PathOf(creature).Count)
                .ToList();
        }

        public string NextRegion(GameState state, CreatureState creature)
        {
            return PathOf(creature).FirstOrDefault(region => region == Citadel || state.Creatures.All(other => other.RegionId != region)) ?? Citadel;
        }

        public IReadOnlyList<MarchForecast> Forecast(GameState state)
        {
            GameState future = state.Copy();
            List<MarchForecast> forecasts = new List<MarchForecast>();
            foreach (CreatureState creature in InOrder(future))
            {
                string next = NextRegion(future, creature);
                forecasts.Add(new MarchForecast(creature.Key, creature.RegionId, PathOf(creature), next));
                creature.RegionId = next;
                if (next == Citadel)
                {
                    future.Creatures.Remove(creature);
                }
            }

            return forecasts;
        }

        private IReadOnlyList<string> PathOf(CreatureState creature)
        {
            return _graph.ShortestPath(creature.RegionId, Citadel);
        }
    }
}
