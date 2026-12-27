namespace Veilleurs.Core
{
    internal sealed class Movement
    {
        private readonly GameContext _context;
        private readonly RegionGraph _graph;
        private readonly HeroCondition _condition;
        private readonly Story _story;
        private readonly FogReveal _fog;
        private readonly Victory _victory;

        public Movement(
            GameContext context,
            RegionGraph graph,
            HeroCondition condition,
            Story story,
            FogReveal fog,
            Victory victory)
        {
            _context = context;
            _graph = graph;
            _condition = condition;
            _story = story;
            _fog = fog;
            _victory = victory;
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
                _fog.Reveal(hero);
                return Refusal.None;
            }

            if (!Travel(hero, regionId))
            {
                return Refusal.NotEnoughCycles;
            }

            _fog.Reveal(hero);
            return Refusal.None;
        }

        private bool Travel(HeroState hero, string regionId)
        {
            bool moved = false;
            foreach (string step in _graph.CheapestPath(hero.RegionId, regionId))
            {
                if (_graph.EntryCost(step) > hero.Cycles)
                {
                    break;
                }

                moved = true;
                if (Enter(hero, step))
                {
                    break;
                }
            }

            return moved;
        }

        private bool Enter(HeroState hero, string regionId)
        {
            string from = hero.RegionId;
            _condition.Pay(hero, _graph.EntryCost(regionId));
            hero.RegionId = regionId;
            _context.Emit(new HeroMoved(hero.Id, from, regionId));
            bool interrupted = _story.HeroEntered(hero);
            _victory.Check();
            return interrupted || _context.IsOver;
        }
    }
}
