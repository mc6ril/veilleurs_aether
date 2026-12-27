using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    public sealed class MovePlanner
    {
        private readonly RegionGraph _graph;

        public MovePlanner(RegionGraph graph)
        {
            _graph = graph;
        }

        public MovePlan Plan(HeroState hero, string regionId)
        {
            int entryCost = _graph.EntryCost(regionId);
            if (_graph.AreNeighbors(hero.RegionId, regionId) && HeroCycles.CanPay(hero, entryCost))
            {
                return PlanFor(hero, new[] { regionId }, regionId);
            }

            int cycles = 0;
            List<string> steps = _graph.CheapestPath(hero.RegionId, regionId)
                .TakeWhile(step => (cycles += _graph.EntryCost(step)) <= hero.Cycles)
                .ToList();
            return PlanFor(hero, steps, regionId);
        }

        private MovePlan PlanFor(HeroState hero, IReadOnlyList<string> steps, string regionId)
        {
            int cost = steps.Sum(_graph.EntryCost);
            int overtime = HeroCycles.OvertimeFor(hero, cost);
            return new MovePlan(steps, cost - overtime, overtime, steps.LastOrDefault() == regionId);
        }
    }
}
