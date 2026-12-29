using System;
using System.Collections.Generic;
using System.Linq;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class BotReflexes
    {
        private readonly BotStyle _style;
        private readonly Random _random;
        private readonly HashSet<string> _idleHeroes = new HashSet<string>();
        private int _plannedDay;

        public BotReflexes(BotStyle style, int seed)
        {
            _style = style;
            _random = new Random(seed);
        }

        public static string PlayerOf(GameState state, string heroId)
        {
            return state.Players.First(player => player.HeroIds.Contains(heroId)).Id;
        }

        public static GameState Seen(GameState state)
        {
            GameState seen = state.Copy();
            seen.Creatures.RemoveAll(creature => !CreatureSight.IsSeen(state, creature));
            return seen;
        }

        public bool IsIdle(string heroId)
        {
            return _idleHeroes.Contains(heroId);
        }

        public void PlanDay(GameState state)
        {
            if (state.Day == _plannedDay)
            {
                return;
            }

            _plannedDay = state.Day;
            _idleHeroes.Clear();
            _idleHeroes.UnionWith(state.Heroes.Select(hero => hero.Id).Where(_ => _random.NextDouble() < _style.IdleRate));
        }

        public GameAction AnswerFight(GameState state)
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

        public static GameAction ShareInWillpower(GameState state)
        {
            Dictionary<string, int> willpower = state.Reward.HeroIds.ToDictionary(id => id, id => state.Heroes.Single(hero => hero.Id == id).Willpower);
            Dictionary<string, int> shares = state.Reward.HeroIds.ToDictionary(id => id, _ => 0);
            for (int point = 0; point < state.Reward.Amount; point++)
            {
                shares[shares.Keys.OrderBy(id => willpower[id] + shares[id]).First()]++;
            }

            string sharer = state.Reward.HeroIds[0];
            return new ShareReward(PlayerOf(state, sharer), sharer, shares, new Dictionary<string, int>());
        }

        private static GameAction Flip(FightState fight, string player, string heroId)
        {
            var best = fight.Rolls.SelectMany(roll => roll.Dice.Select((value, index) => new
            {
                roll.HeroId,
                Index = index,
                Gain = 7 - value - Math.Max(roll.HeroId == "forgeron" ? 3 : 0, roll.Dice.Max())
            })).OrderByDescending(choice => choice.Gain).First();
            return best.Gain > 0 ? (GameAction)new FlipDie(player, heroId, best.HeroId, best.Index) : new KeepDice(player, heroId);
        }
    }
}
