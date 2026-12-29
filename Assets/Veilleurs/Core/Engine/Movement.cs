namespace Veilleurs.Core
{
    internal sealed class Movement
    {
        private readonly GameContext _context;
        private readonly RegionGraph _graph;
        private readonly MovePlanner _planner;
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
            _planner = new MovePlanner(graph);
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

            MovePlan plan = _planner.Plan(hero, regionId);
            if (!plan.IsPossible)
            {
                return Refusal.NotEnoughCycles;
            }

            foreach (string step in plan.Steps)
            {
                if (Enter(hero, step))
                {
                    break;
                }
            }

            _fog.Reveal(hero);
            return Refusal.None;
        }

        private bool Enter(HeroState hero, string regionId)
        {
            string from = hero.RegionId;
            _condition.Pay(hero, _graph.EntryCost(regionId));
            hero.RegionId = regionId;
            if (!hero.VisitedRegions.Contains(regionId))
            {
                hero.VisitedRegions.Add(regionId);
            }

            _context.Emit(new HeroMoved(hero.Id, from, regionId));
            bool interrupted = _story.HeroEntered(hero);
            _victory.Check();
            return interrupted || _context.IsOver;
        }
    }
}
