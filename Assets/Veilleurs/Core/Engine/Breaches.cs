using System.Linq;

namespace Veilleurs.Core
{
    internal sealed class Breaches
    {
        private readonly GameContext _context;
        private readonly HeroCondition _condition;
        private readonly CreatureRoster _creatures;
        private readonly Story _story;

        public Breaches(GameContext context, HeroCondition condition, CreatureRoster creatures, Story story)
        {
            _context = context;
            _condition = condition;
            _creatures = creatures;
            _story = story;
        }

        private GameState State => _context.State;

        public Refusal Close(HeroState hero)
        {
            if (!State.OpenBreaches.Contains(hero.RegionId))
            {
                return Refusal.NoBreachHere;
            }

            if (State.Creatures.Exists(creature => creature.RegionId == hero.RegionId))
            {
                return Refusal.BreachGuarded;
            }

            int cost = BreachCost.Of(_context.Chronicle, State, DefinitionOf(hero.RegionId));
            if (!_condition.CanPay(hero, cost))
            {
                return Refusal.NotEnoughCycles;
            }

            _condition.Pay(hero, cost);
            State.OpenBreaches.Remove(hero.RegionId);
            if (State.RumblingBreach == hero.RegionId)
            {
                State.RumblingBreach = null;
            }

            _context.Emit(new BreachClosed(hero.Id, hero.RegionId));
            _story.BreachClosed(hero);
            return Refusal.None;
        }

        public void Rumble()
        {
            State.RumblingBreach = null;
            if (State.OpenBreaches.Count == 0)
            {
                return;
            }

            int drawn = _context.Dice.Roll(_context.Chronicle.Breaches.Count) - 1;
            string regionId = _context.Chronicle.Breaches[drawn].RegionId;
            if (State.OpenBreaches.Contains(regionId))
            {
                State.RumblingBreach = regionId;
                _context.Emit(new BreachRumbled(regionId));
            }
        }

        public void Erupt()
        {
            if (State.RumblingBreach == null || _context.IsOver)
            {
                return;
            }

            BreachDefinition breach = DefinitionOf(State.RumblingBreach);
            _creatures.Add(new CreaturePlacement(breach.CreatureKey(State.Day), breach.CreatureId, breach.RegionId, false));
        }

        private BreachDefinition DefinitionOf(string regionId)
        {
            return _context.Chronicle.Breaches.Single(breach => breach.RegionId == regionId);
        }
    }
}
