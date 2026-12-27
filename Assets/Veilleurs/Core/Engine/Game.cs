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
        private readonly CreatureRoster _creatures;
        private readonly Fighting _fighting;
        private readonly RewardSharing _rewards;

        private Game(GameDefinition definition, GameState state, IDice dice)
        {
            _context = new GameContext(definition, state, dice);
            RegionGraph graph = new RegionGraph(definition.Regions);
            _condition = new HeroCondition(_context);
            _movement = new Movement(_context, graph, _condition);
            _night = new Night(_context, _condition);
            _creatures = new CreatureRoster(_context);
            _rewards = new RewardSharing(_context, _condition);
            _fighting = new Fighting(_context, graph, _condition, new FightDamage(_context, _condition), _rewards);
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
            Game game = new Game(definition, state, dice);
            game.SetUp();
            return game;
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

        private void SetUp()
        {
            foreach (CreaturePlacement placement in _context.Definition.Chronicle.Creatures)
            {
                _creatures.Add(placement);
            }

            _context.TakeFacts();
        }

        private Refusal Check(GameAction action)
        {
            PlayerState player = _context.State.Players.Find(candidate => candidate.Id == action.PlayerId);
            if (player == null || !player.HeroIds.Contains(action.HeroId))
            {
                return Refusal.NotYourHero;
            }

            if (_context.State.Reward != null && !(action is ShareReward))
            {
                return Refusal.RewardPending;
            }

            if (action is FightAnswer || action is ShareReward)
            {
                return Refusal.None;
            }

            if (_context.State.Fight != null)
            {
                return Refusal.FightInProgress;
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
                case StartFight start:
                    return _fighting.Start(hero, start.CreatureKey);
                case FightAnswer answer:
                    return _fighting.Answer(answer);
                case ShareReward share:
                    return _rewards.Share(hero.Id, share.Shares);
                default:
                    throw new ArgumentException("Action inconnue : " + action.GetType().Name, nameof(action));
            }
        }

        private void Settle()
        {
            if (_context.State.Fight != null || _context.State.Reward != null)
            {
                return;
            }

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
