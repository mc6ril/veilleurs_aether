using System;
using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    public sealed class Game
    {
        private readonly GameContext _context;
        private readonly HeroCondition _condition;
        private readonly CreatureRoster _creatures;
        private readonly ItemHandling _items;
        private readonly Movement _movement;
        private readonly Story _story;
        private readonly Purse _purse;
        private readonly Trading _trading;
        private readonly WellDrinking _wells;
        private readonly Breaches _breaches;
        private readonly MoveUndo _undo;
        private readonly Night _night;
        private readonly RewardSharing _rewards;
        private readonly Fighting _fighting;
        private readonly Victory _victory;

        private Game(GameDefinition definition, GameState state, IDice dice)
        {
            _context = new GameContext(definition, state, dice);
            RegionGraph graph = new RegionGraph(definition.Regions);
            _condition = new HeroCondition(_context);
            _creatures = new CreatureRoster(_context);
            _purse = new Purse(_context);
            _story = new Story(_context, _condition, _creatures, _purse);
            RustClock rust = new RustClock(_context, _story);
            _items = new ItemHandling(_context, _story);
            _victory = new Victory(_context);
            _movement = new Movement(_context, graph, _condition, _story, new FogReveal(_context, _story), _victory);
            _undo = new MoveUndo(_context);
            _trading = new Trading(_context, _purse, _story);
            _wells = new WellDrinking(_context, _condition);
            _breaches = new Breaches(_context, _condition, _creatures, _story);
            _night = new Night(_context, _condition, new CreatureMarch(_context, _story), rust, _wells, _breaches, new Companions(_context));
            _rewards = new RewardSharing(_context, _condition, _purse);
            _fighting = new Fighting(_context, graph, _condition, new FightDamage(_context, _condition), _rewards, _story, rust);
        }

        public static Game Create(GameDefinition definition, IReadOnlyList<string> playerIds, IDice dice)
        {
            IReadOnlyList<DefinitionProblem> problems = new DefinitionCheck(definition).Problems();
            if (problems.Count > 0)
            {
                throw new InvalidDefinitionException(problems);
            }

            Game game = new Game(definition, StartingState(definition, playerIds), dice);
            game.Prepare();
            return game;
        }

        public static Game Restore(GameDefinition definition, GameState saved, IDice dice)
        {
            if (saved.ChronicleId != definition.Chronicle.Id || saved.ChronicleVersion != definition.Chronicle.Version)
            {
                throw new ArgumentException("La sauvegarde vient d'une autre Chronique ou d'une autre version.", nameof(saved));
            }

            return new Game(definition, saved.Copy(), dice);
        }

        public GameState PublicSnapshot()
        {
            GameState copy = _context.State.Copy();
            copy.DiceState = 0;
            return copy;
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
            HeroState before = refusal == Refusal.None ? _context.Hero(action.HeroId).Copy() : null;
            if (refusal == Refusal.None)
            {
                refusal = Apply(action, _context.Hero(action.HeroId));
            }

            if (refusal != Refusal.None)
            {
                return new ActionResult(refusal, firstFactNumber, Array.Empty<Fact>());
            }

            Settle();
            IReadOnlyList<Fact> facts = _context.TakeFacts();
            _undo.Remember(action, before, facts);
            return new ActionResult(Refusal.None, firstFactNumber, facts);
        }

        private static GameState StartingState(GameDefinition definition, IReadOnlyList<string> playerIds)
        {
            ChronicleDefinition chronicle = definition.Chronicle;
            return new GameState
            {
                ChronicleId = chronicle.Id,
                ChronicleVersion = chronicle.Version,
                Rust = chronicle.RustStart,
                Shields = CitadelShields.For(definition.Heroes.Count),
                ObjectiveId = chronicle.ObjectiveId,
                Day = 1,
                Players = HeroAssignment.Share(playerIds, definition.Heroes.Select(hero => hero.Id).ToList()),
                Heroes = definition.Heroes.Select(hero => new HeroState
                {
                    Id = hero.Id,
                    RegionId = chronicle.StartRegionId,
                    Willpower = HeroCondition.StartingWillpower,
                    Force = HeroCondition.StartingForce,
                    Cycles = HeroCycles.PerDay
                }).ToList(),
                Items = chronicle.Items.Select(item => new ItemState { ItemId = item.ItemId, RegionId = item.RegionId }).ToList(),
                Fogs = chronicle.Fogs.Select(fog => fog.RegionId).ToList(),
                OpenBreaches = chronicle.Breaches.Select(breach => breach.RegionId).ToList()
            };
        }

        private void Prepare()
        {
            foreach (CreaturePlacement placement in _context.Chronicle.Creatures)
            {
                _creatures.Add(placement);
            }

            _breaches.Rumble();

            _context.TakeFacts();
        }

        private Refusal Check(GameAction action)
        {
            if (_context.IsOver)
            {
                return Refusal.GameOver;
            }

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

            return !(action is UndoMove) && _context.Hero(action.HeroId).DayEnded ? Refusal.DayEnded : Refusal.None;
        }

        private Refusal Apply(GameAction action, HeroState hero)
        {
            switch (action)
            {
                case MoveHero move:
                    return _movement.Move(hero, move.RegionId);
                case UndoMove _:
                    return _undo.Undo(hero.Id);
                case EndDay _:
                    _condition.EndDay(hero);
                    return Refusal.None;
                case PickItem pick:
                    return _items.Pick(hero, pick.ItemId);
                case DropItem drop:
                    return _items.Drop(hero, drop.ItemId);
                case GiveItem give:
                    return _items.Give(hero, give.ItemId, give.ReceiverHeroId);
                case GiveGold gold:
                    return _purse.Give(hero, gold.Amount, gold.ReceiverHeroId);
                case BuyOffer buy:
                    return _trading.Buy(hero, buy.OfferId);
                case DrinkWell _:
                    return _wells.Drink(hero);
                case CloseBreach _:
                    return _breaches.Close(hero);
                case StartFight start:
                    return _fighting.Start(hero, start.CreatureKey);
                case FightAnswer answer:
                    return _fighting.Answer(answer);
                case ShareReward share:
                    return _rewards.Share(hero.Id, share.Willpower, share.Gold);
                default:
                    throw new ArgumentException("Action inconnue : " + action.GetType().Name, nameof(action));
            }
        }

        private void Settle()
        {
            _story.ItemsMet();
            _victory.Check();
            if (_context.IsOver || _context.State.Fight != null || _context.State.Reward != null)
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
