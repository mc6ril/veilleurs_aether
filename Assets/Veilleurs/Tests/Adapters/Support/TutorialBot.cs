using System.Collections.Generic;
using System.Linq;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class TutorialBot
    {
        private static readonly string[] ScratchMarks = { "corniche", "lisiere", "foret" };
        private static readonly string[] CouronneTeam = { "lame", "archere" };

        private readonly GameDefinition _definition;
        private readonly RegionGraph _graph;
        private readonly BotStyle _style;
        private readonly BotReflexes _reflexes;
        private readonly BotDefense _defense;

        public TutorialBot(GameDefinition definition, BotStyle style, int seed)
        {
            _definition = definition;
            _graph = new RegionGraph(definition.Regions);
            _style = style;
            _reflexes = new BotReflexes(style, seed);
            _defense = new BotDefense(definition);
        }

        public GameAction Next(GameState state)
        {
            _reflexes.PlanDay(state);
            if (state.Reward != null)
            {
                return BotReflexes.ShareInWillpower(state);
            }

            return state.Fight != null ? _reflexes.AnswerFight(state) : Act(BotReflexes.Seen(state));
        }

        private GameAction Act(GameState state)
        {
            List<HeroState> free = state.Heroes.Where(hero => !hero.DayEnded).ToList();
            HeroState idle = free.Find(hero => _reflexes.IsIdle(hero.Id));
            if (idle != null)
            {
                return new EndDay(BotReflexes.PlayerOf(state, idle.Id), idle.Id);
            }

            foreach (HeroState hero in free)
            {
                string player = BotReflexes.PlayerOf(state, hero.Id);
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

            return Attack(state, free) ?? new EndDay(BotReflexes.PlayerOf(state, free[0].Id), free[0].Id);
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
                    return new StartFight(BotReflexes.PlayerOf(state, ready[0].Id), ready[0].Id, creature.Key);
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
            if (state.ObjectiveId == "colosse")
            {
                return state.Creatures.Find(creature => creature.Key == "colosse")?.RegionId;
            }

            string post = _defense.PostOf(state, hero);
            if (post != null)
            {
                return post;
            }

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

            if (state.ObjectiveId == "rampant")
            {
                return ScratchMarks.First(state.Fogs.Contains);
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
