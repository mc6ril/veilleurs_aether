using System;
using System.Collections.Generic;
using System.Linq;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class ChronicleOneBot
    {
        private const string Premiere = "premiere";
        private const string Lair = "gouffres";
        private const string GuardedBreach = "foret";
        private const string Port = "port";
        private const string Sanctuary = "sanctuaire";
        private const string Laboratories = "laboratoires";

        private const string Edric = "edric";
        private const string Lise = "lise";

        private static readonly string[] Scouts = { "lame", "archere" };

        private readonly GameDefinition _definition;
        private readonly RegionGraph _graph;
        private readonly BotStyle _style;
        private readonly int _breachesToClose;
        private readonly BotReflexes _reflexes;
        private readonly BotDefense _defense;

        public ChronicleOneBot(GameDefinition definition, BotStyle style, int breachesToClose, int seed)
        {
            _definition = definition;
            _graph = new RegionGraph(definition.Regions);
            _style = style;
            _breachesToClose = breachesToClose;
            _reflexes = new BotReflexes(style, seed);
            _defense = new BotDefense(definition);
        }

        private ChronicleDefinition Chronicle => _definition.Chronicle;

        private int ForcePrice => Chronicle.Merchants[0].Offers.Single(offer => offer.Id == "force").Price;

        public GameAction Next(GameState state)
        {
            _reflexes.PlanDay(state);
            if (state.Reward != null)
            {
                return Share(state);
            }

            return state.Fight != null ? _reflexes.AnswerFight(state) : Act(BotReflexes.Seen(state));
        }

        private GameAction Share(GameState state)
        {
            Dictionary<string, int> willpower = state.Reward.HeroIds.ToDictionary(id => id, id => state.Heroes.Single(hero => hero.Id == id).Willpower);
            Dictionary<string, int> shares = state.Reward.HeroIds.ToDictionary(id => id, _ => 0);
            int comfort = IsLate(state) ? int.MaxValue : 9;
            int left = state.Reward.Amount;
            while (left > 0)
            {
                string weakest = shares.Keys.OrderBy(id => willpower[id] + shares[id]).First();
                if (willpower[weakest] + shares[weakest] >= comfort)
                {
                    break;
                }

                shares[weakest]++;
                left--;
            }

            string sharer = state.Reward.HeroIds[0];
            string richest = state.Reward.HeroIds.OrderByDescending(id => state.Heroes.Single(hero => hero.Id == id).Gold).First();
            return new ShareReward(BotReflexes.PlayerOf(state, sharer), sharer, shares, new Dictionary<string, int> { [richest] = left });
        }

        private bool IsLate(GameState state)
        {
            return state.Rust >= Chronicle.RustLimit - 5;
        }

        private bool IsStriking(GameState state)
        {
            return IsLate(state) || Chronicle.Breaches.Count - state.OpenBreaches.Count >= _breachesToClose;
        }

        private GameAction Act(GameState state)
        {
            List<HeroState> free = state.Heroes.Where(hero => !hero.DayEnded).ToList();
            HeroState idle = free.Find(hero => _reflexes.IsIdle(hero.Id));
            if (idle != null)
            {
                return new EndDay(BotReflexes.PlayerOf(state, idle.Id), idle.Id);
            }

            return free.Select(hero => UseRegion(state, hero)).FirstOrDefault(action => action != null)
                ?? Attack(state, free)
                ?? free.Select(hero => Walk(state, hero)).FirstOrDefault(action => action != null)
                ?? new EndDay(BotReflexes.PlayerOf(state, free[0].Id), free[0].Id);
        }

        private GameAction UseRegion(GameState state, HeroState hero)
        {
            string player = BotReflexes.PlayerOf(state, hero.Id);
            if (hero.RegionId == Port && hero.Gold >= ForcePrice)
            {
                return new BuyOffer(player, hero.Id, "force");
            }

            HeroState banker = state.Heroes.Where(other => other.RegionId == hero.RegionId && !other.DayEnded).OrderByDescending(other => other.Gold).First();
            if (hero.Gold > 0 && banker != hero)
            {
                return new GiveGold(player, hero.Id, hero.Gold, banker.Id);
            }

            ItemState companion = state.Items.Find(item => item.RegionId == hero.RegionId && (item.ItemId == Edric || (item.ItemId == Lise && item.RegionId != Chronicle.CitadelId)));
            if (companion != null)
            {
                return new PickItem(player, hero.Id, companion.ItemId);
            }

            if (hero.Willpower <= 14 && Chronicle.Wells.Any(well => well.RegionId == hero.RegionId) && !state.DriedWells.Contains(hero.RegionId))
            {
                return new DrinkWell(player, hero.Id);
            }

            BreachDefinition breach = Chronicle.Breaches.FirstOrDefault(candidate => candidate.RegionId == hero.RegionId && state.OpenBreaches.Contains(hero.RegionId));
            bool canClose = breach != null && hero.Cycles >= BreachCost.Of(Chronicle, state, breach) && state.Creatures.All(creature => creature.RegionId != hero.RegionId);
            return canClose ? new CloseBreach(player, hero.Id) : null;
        }

        private GameAction Attack(GameState state, List<HeroState> free)
        {
            foreach (CreatureState creature in state.Creatures)
            {
                int rounds = creature.DefinitionId == "rampant" ? 2 : 4;
                List<HeroState> ready = free.Where(hero => hero.Cycles >= rounds && IsInRange(hero, creature)).ToList();
                if (ready.Count >= TeamFor(state, creature) && (creature.Key != Premiere || IsStriking(state)))
                {
                    return new StartFight(BotReflexes.PlayerOf(state, ready[0].Id), ready[0].Id, creature.Key);
                }
            }

            return null;
        }

        private int TeamFor(GameState state, CreatureState creature)
        {
            switch (creature.DefinitionId)
            {
                case "rampant":
                    return _style.MinimumTeam;
                case Premiere:
                    return state.Rust >= Chronicle.RustLimit - 1 ? 1 : 4;
                default:
                    return 3;
            }
        }

        private bool IsInRange(HeroState hero, CreatureState creature)
        {
            bool isRanged = _definition.Heroes.Single(definition => definition.Id == hero.Id).Range == HeroRange.Ranged;
            return hero.RegionId == creature.RegionId || (isRanged && _graph.AreNeighbors(hero.RegionId, creature.RegionId));
        }

        private GameAction Walk(GameState state, HeroState hero)
        {
            string goal = GoalOf(state, hero);
            if (goal == null || goal == hero.RegionId || _graph.EntryCost(_graph.CheapestPath(hero.RegionId, goal)[0]) > hero.Cycles)
            {
                return null;
            }

            return new MoveHero(BotReflexes.PlayerOf(state, hero.Id), hero.Id, goal);
        }

        private int Distance(string from, string to)
        {
            return from == to ? 0 : _graph.CheapestPath(from, to).Sum(_graph.EntryCost);
        }

        private string GoalOf(GameState state, HeroState hero)
        {
            string post = _defense.PostOf(state, hero);
            if (post != null)
            {
                return post;
            }

            if (hero.Items.Contains("carnet"))
            {
                return ItemPlace.RegionOf(state, Edric) ?? Sanctuary;
            }

            if (hero.Items.Contains(Lise))
            {
                return Chronicle.CitadelId;
            }

            if (hero.Items.Contains("cloche") && !IsStriking(state))
            {
                return Port;
            }

            bool isBuyer = hero.Gold >= ForcePrice && !IsLate(state) && Distance(hero.RegionId, Port) <= hero.Gold;
            if (isBuyer)
            {
                return Port;
            }

            string lise = ItemPlace.RegionOf(state, Lise);
            if (lise != null && lise != Chronicle.CitadelId && !IsLate(state) && !hero.Items.Contains(Edric) && Distance(hero.RegionId, lise) <= 3)
            {
                return lise;
            }

            string edric = ItemPlace.RegionOf(state, Edric);
            if (!IsLate(state) && state.Items.Exists(item => item.ItemId == Edric) && Distance(hero.RegionId, edric) <= 4
                && state.Heroes.OrderBy(other => Distance(other.RegionId, edric)).First() == hero)
            {
                return edric;
            }

            if (IsStriking(state))
            {
                return Lair;
            }

            CreatureState prey = state.Creatures.Find(creature => creature.DefinitionId == "rampant" && Distance(hero.RegionId, creature.RegionId) <= 2);
            if (prey != null && hero.Cycles >= 2)
            {
                return prey.RegionId;
            }

            return SecretNear(state, hero) ?? Mission(state, hero);
        }

        private string SecretNear(GameState state, HeroState hero)
        {
            return !_style.IsCurious || hero.Cycles < 2 ? null : _definition.Regions.Single(region => region.Id == hero.RegionId).Neighbors
                .FirstOrDefault(id => state.Fogs.Contains(id) && _graph.EntryCost(id) == 1);
        }

        private string Mission(GameState state, HeroState hero)
        {
            if (Scouts.Contains(hero.Id))
            {
                string discovery = new[] { Sanctuary, Laboratories }.FirstOrDefault(state.Fogs.Contains);
                if (discovery != null)
                {
                    return discovery;
                }
            }

            return Chronicle.Breaches.Select(breach => breach.RegionId)
                .Where(state.OpenBreaches.Contains)
                .OrderBy(id => id == GuardedBreach)
                .FirstOrDefault() ?? Lair;
        }
    }
}
