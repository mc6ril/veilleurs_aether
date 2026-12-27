using System;
using System.Collections.Generic;
using System.Linq;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class TutorialBot
    {
        private static readonly string[] CouronneTeam = { "lame", "archere" };

        private readonly GameDefinition _definition;
        private readonly RegionGraph _graph;
        private readonly BotStyle _style;
        private readonly Random _random;
        private readonly HashSet<string> _idleHeroes = new HashSet<string>();
        private int _plannedDay;

        public TutorialBot(GameDefinition definition, BotStyle style, int seed)
        {
            _definition = definition;
            _graph = new RegionGraph(definition.Regions);
            _style = style;
            _random = new Random(seed);
        }

        public GameAction Next(GameState state)
        {
            PlanDay(state);
            if (state.Reward != null)
            {
                return Share(state);
            }

            return state.Fight != null ? AnswerFight(state) : Act(state);
        }

        private static string PlayerOf(GameState state, string heroId)
        {
            return state.Players.First(player => player.HeroIds.Contains(heroId)).Id;
        }

        private static GameAction Share(GameState state)
        {
            Dictionary<string, int> willpower = state.Reward.HeroIds.ToDictionary(id => id, id => state.Heroes.Single(hero => hero.Id == id).Willpower);
            Dictionary<string, int> shares = state.Reward.HeroIds.ToDictionary(id => id, _ => 0);
            for (int point = 0; point < state.Reward.Amount; point++)
            {
                shares[shares.Keys.OrderBy(id => willpower[id] + shares[id]).First()]++;
            }

            string sharer = state.Reward.HeroIds[0];
            return new ShareReward(PlayerOf(state, sharer), sharer, shares);
        }

        private void PlanDay(GameState state)
        {
            if (state.Day == _plannedDay)
            {
                return;
            }

            _plannedDay = state.Day;
            _idleHeroes.Clear();
            _idleHeroes.UnionWith(state.Heroes.Select(hero => hero.Id).Where(_ => _random.NextDouble() < _style.IdleRate));
        }

        private GameAction AnswerFight(GameState state)
        {
            FightState fight = state.Fight;
            HeroState hero = state.Heroes.Single(candidate => candidate.Id == fight.Awaited[0]);
            string player = PlayerOf(state, hero.Id);
            switch (fight.Phase)
            {
                case FightPhase.Gathering:
                    return _idleHeroes.Contains(hero.Id) ? (GameAction)new DeclineFight(player, hero.Id) : new JoinFight(player, hero.Id);
                case FightPhase.Flipping:
                    return Flip(fight, player, hero.Id);
                default:
                    bool retreats = hero.Willpower <= _style.RetreatWillpower || (hero.Cycles == 0 && !_style.UsesOvertime);
                    return retreats ? (GameAction)new LeaveFight(player, hero.Id) : new ContinueFight(player, hero.Id);
            }
        }

        private GameAction Flip(FightState fight, string player, string heroId)
        {
            var best = fight.Rolls.SelectMany(roll => roll.Dice.Select((value, index) => new
            {
                roll.HeroId,
                Index = index,
                Gain = 7 - value - Math.Max(roll.HeroId == "forgeron" ? 3 : 0, roll.Dice.Max())
            })).OrderByDescending(choice => choice.Gain).First();
            return best.Gain > 0 ? (GameAction)new FlipDie(player, heroId, best.HeroId, best.Index) : new KeepDice(player, heroId);
        }

        private GameAction Act(GameState state)
        {
            List<HeroState> free = state.Heroes.Where(hero => !hero.DayEnded).ToList();
            HeroState idle = free.Find(hero => _idleHeroes.Contains(hero.Id));
            if (idle != null)
            {
                return new EndDay(PlayerOf(state, idle.Id), idle.Id);
            }

            foreach (HeroState hero in free)
            {
                string player = PlayerOf(state, hero.Id);
                ItemState item = state.Items.Find(candidate => candidate.RegionId == hero.RegionId);
                if (item != null)
                {
                    return new PickItem(player, hero.Id, item.ItemId);
                }

                string goal = GoalOf(state, hero);
                if (goal != null && goal != hero.RegionId && CanStepTowards(hero, goal))
                {
                    return new MoveHero(player, hero.Id, goal);
                }
            }

            return Attack(state, free) ?? new EndDay(PlayerOf(state, free[0].Id), free[0].Id);
        }

        private bool CanStepTowards(HeroState hero, string goal)
        {
            return _graph.EntryCost(_graph.CheapestPath(hero.RegionId, goal)[0]) <= hero.Cycles;
        }

        private GameAction Attack(GameState state, List<HeroState> free)
        {
            foreach (CreatureState creature in state.Creatures)
            {
                List<HeroState> ready = free.Where(hero => hero.RegionId == creature.RegionId && hero.Cycles >= 2).ToList();
                if (ready.Count >= _style.MinimumTeam)
                {
                    return new StartFight(PlayerOf(state, ready[0].Id), ready[0].Id, creature.Key);
                }
            }

            return null;
        }

        private string NearbyFog(GameState state, HeroState hero)
        {
            return _definition.Regions.Single(region => region.Id == hero.RegionId).Neighbors
                .FirstOrDefault(id => state.Fogs.Contains(id) && _graph.EntryCost(id) <= hero.Cycles);
        }

        private string GoalOf(GameState state, HeroState hero)
        {
            string citadel = _definition.Chronicle.CitadelId;
            if (hero.Items.Contains("relique"))
            {
                return citadel;
            }

            ItemState item = state.Items.FirstOrDefault();
            if (item != null)
            {
                return item.RegionId;
            }

            string secret = _style.IsCurious ? NearbyFog(state, hero) : null;
            if (secret != null)
            {
                return secret;
            }

            CreatureState guardian = state.Creatures.Find(creature => creature.Immobile);
            if (guardian != null)
            {
                return guardian.RegionId;
            }

            if (state.ObjectiveId == "lanternes" && hero.Id == "lame")
            {
                return "allee";
            }

            if (state.Fogs.Contains("jardins"))
            {
                return "jardins";
            }

            if (state.ObjectiveId != "sceaux")
            {
                return state.TriggeredEvents.Contains("sentinelle-vaincue") ? null : citadel;
            }

            string teamPlace = CouronneTeam.Contains(hero.Id) ? "couronne" : "plateaux";
            if (state.Fogs.Contains(teamPlace))
            {
                return teamPlace;
            }

            return citadel;
        }
    }
}
