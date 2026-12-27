using System;
using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    public sealed class Game
    {
        private readonly GameContext _context;
        private readonly HeroCondition _condition;
        private readonly Movement _movement;
        private readonly Night _night;

        private Game(GameDefinition definition, GameState state, IDice dice)
        {
            _context = new GameContext(definition, state, dice);
            RegionGraph graph = new RegionGraph(definition.Regions);
            _condition = new HeroCondition(_context);
            _movement = new Movement(_context, graph, _condition);
            _night = new Night(_context, _condition);
        }

        public static Game Create(GameDefinition definition, IReadOnlyList<string> playerIds, IDice dice)
        {
            GameState state = new GameState
            {
                Day = 1,
                Players = HeroAssignment.Share(playerIds, definition.Heroes.Select(hero => hero.Id).ToList()),
                Heroes = definition.Heroes.Select(hero => new HeroState
                {
                    Id = hero.Id,
                    RegionId = definition.Chronicle.StartRegionId,
                    Willpower = HeroCondition.StartingWillpower,
                    Force = HeroCondition.StartingForce,
                    Cycles = HeroCondition.CyclesPerDay
                }).ToList()
            };
            return new Game(definition, state, dice);
        }

        public GameState Snapshot()
        {
            GameState copy = _context.State.Copy();
            copy.DiceState = _context.Dice.State;
            return copy;
        }

        public ActionResult Execute(GameAction action)
        {
            int firstFactNumber = _context.State.NextFactNumber;
            Refusal refusal = Check(action);
            if (refusal == Refusal.None)
            {
                refusal = Apply(action, _context.Hero(action.HeroId));
            }

            if (refusal != Refusal.None)
            {
                return new ActionResult(refusal, firstFactNumber, Array.Empty<Fact>());
            }

            Settle();
            return new ActionResult(Refusal.None, firstFactNumber, _context.TakeFacts());
        }

        private Refusal Check(GameAction action)
        {
            PlayerState player = _context.State.Players.Find(candidate => candidate.Id == action.PlayerId);
            if (player == null || !player.HeroIds.Contains(action.HeroId))
            {
                return Refusal.NotYourHero;
            }

            return _context.Hero(action.HeroId).DayEnded ? Refusal.DayEnded : Refusal.None;
        }

        private Refusal Apply(GameAction action, HeroState hero)
        {
            switch (action)
            {
                case MoveHero move:
                    return _movement.Move(hero, move.RegionId);
                case EndDay _:
                    _condition.EndDay(hero);
                    return Refusal.None;
                default:
                    throw new ArgumentException("Action inconnue : " + action.GetType().Name, nameof(action));
            }
        }

        private void Settle()
        {
            foreach (HeroState hero in _context.State.Heroes.Where(hero => !hero.DayEnded && !_condition.CanPay(hero, 1)))
            {
                _condition.EndDay(hero);
            }

            if (_context.State.Heroes.All(hero => hero.DayEnded))
            {
                _night.Fall();
            }
        }
    }
}
