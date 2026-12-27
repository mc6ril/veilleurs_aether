namespace Veilleurs.Core
{
    internal sealed class Movement
    {
        private readonly GameContext _context;
        private readonly RegionGraph _graph;
        private readonly HeroCondition _condition;

        public Movement(GameContext context, RegionGraph graph, HeroCondition condition)
        {
            _context = context;
            _graph = graph;
            _condition = condition;
        }

        public Refusal Move(HeroState hero, string regionId)
        {
            if (!_graph.Contains(regionId))
            {
                return Refusal.UnknownRegion;
            }

            if (hero.RegionId == regionId)
            {
                return Refusal.AlreadyThere;
            }

            if (_graph.AreNeighbors(hero.RegionId, regionId) && _condition.CanPay(hero, _graph.EntryCost(regionId)))
            {
                Enter(hero, regionId);
                return Refusal.None;
            }

            return Travel(hero, regionId);
        }

        private Refusal Travel(HeroState hero, string regionId)
        {
            bool moved = false;
            foreach (string step in _graph.CheapestPath(hero.RegionId, regionId))
            {
                if (_graph.EntryCost(step) > hero.Cycles)
                {
                    break;
                }

                Enter(hero, step);
                moved = true;
            }

            return moved ? Refusal.None : Refusal.NotEnoughCycles;
        }

        private void Enter(HeroState hero, string regionId)
        {
            string from = hero.RegionId;
            _condition.Pay(hero, _graph.EntryCost(regionId));
            hero.RegionId = regionId;
            _context.Emit(new HeroMoved(hero.Id, from, regionId));
        }
    }
}
