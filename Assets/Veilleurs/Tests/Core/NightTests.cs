using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class NightTests
    {
        private static World Road => World.Line("citadelle", "b", "c", "d", "e");

        [Test]
        public void R6_1_An_immobile_creature_stays()
        {
            Game game = Road.Creature("1", World.Rampant, "d", immobile: true).Start();

            game.EndDays(World.AllHeroes);

            Assert.That(RegionOf(game, "1"), Is.EqualTo("d"));
        }

        [Test]
        public void R6_2_A_creature_takes_the_shortest_path_to_the_citadel()
        {
            Game game = Road.Path("e", "x", "citadelle").Creature("1", World.Rampant, "e").Start();

            game.EndDays(World.AllHeroes);

            Assert.That(RegionOf(game, "1"), Is.EqualTo("x"));
        }

        [Test]
        public void R6_3_Creatures_move_by_order_then_distance_then_age()
        {
            Game game = Road.Path("citadelle", "x", "y", "z").Path("citadelle", "s", "t")
                .Creature("sentinelle", World.Sentinelle, "t")
                .Creature("loin", World.Rampant, "e")
                .Creature("proche", World.Rampant, "d")
                .Creature("jeune", World.Rampant, "z")
                .Start();

            game.EndDays(World.Lame, World.Archere, World.Tisseur);
            ActionResult result = game.Do(new EndDay(World.Player, World.Forgeron));

            Assert.That(result.Facts.OfType<CreatureMoved>().Select(move => move.CreatureKey),
                Is.EqualTo(new[] { "proche", "jeune", "loin", "sentinelle" }));
        }

        [Test]
        public void R6_4_A_creature_jumps_over_occupied_regions()
        {
            Game game = Road.Creature("1", World.Rampant, "e").Creature("2", World.Rampant, "d", immobile: true)
                .Creature("3", World.Rampant, "c", immobile: true).Start();

            game.EndDays(World.AllHeroes);

            Assert.That(RegionOf(game, "1"), Is.EqualTo("b"));
        }

        [Test]
        public void R6_8_The_forecast_is_exactly_what_happens_at_night()
        {
            GameDefinition definition = Road.Path("citadelle", "x", "y").Creature("1", World.Rampant, "e").Creature("2", World.Rampant, "d", immobile: true)
                .Creature("3", World.Rampant, "c").Creature("4", World.Rampant, "y").Creature("5", World.Rampant, "x").Definition();
            Game game = Game.Create(definition, new[] { World.Player }, new ScriptedDice());
            IReadOnlyList<MarchForecast> forecasts = new MarchPlanner(definition).Forecast(game.Snapshot());

            game.EndDays(World.AllHeroes);

            Assert.That(forecasts.Select(forecast => forecast.CreatureKey), Is.EquivalentTo(new[] { "1", "3", "4", "5" }));
            Assert.That(
                forecasts.Where(forecast => forecast.NextRegionId != "citadelle").Select(forecast => (forecast.CreatureKey, forecast.NextRegionId)),
                Is.EquivalentTo(game.Snapshot().Creatures.Where(creature => !creature.Immobile).Select(creature => (creature.Key, creature.RegionId))));
        }

        [Test]
        public void R6_5_A_creature_reaching_the_citadel_disappears_and_breaks_a_shield()
        {
            Game game = Road.Creature("1", World.Rampant, "b").Start();
            game.EndDays(World.Lame, World.Archere, World.Tisseur);

            ActionResult result = game.Do(new EndDay(World.Player, World.Forgeron));

            Assert.That(result.Single<ShieldBroken>().Shields, Is.EqualTo(0));
            Assert.That(game.Snapshot().Creatures, Is.Empty);
            Assert.That((game.Snapshot().Shields, game.Snapshot().Rust, game.Snapshot().Status), Is.EqualTo((0, 1, GameStatus.InProgress)));
        }

        [Test]
        public void R6_10_Without_shield_the_next_creature_ends_the_game_at_once()
        {
            Game game = Road.Path("citadelle", "x").Creature("1", World.Rampant, "b").Creature("2", World.Rampant, "x").Start();
            game.EndDays(World.Lame, World.Archere, World.Tisseur);

            ActionResult result = game.Do(new EndDay(World.Player, World.Forgeron));

            Assert.That(game.Snapshot().Status, Is.EqualTo(GameStatus.Lost));
            Assert.That(result.Facts.Last(), Is.InstanceOf<GameLost>());
            Assert.That(game.Snapshot().Rust, Is.EqualTo(0));
        }

        [TestCase(1, 4)]
        [TestCase(2, 3)]
        [TestCase(3, 2)]
        [TestCase(4, 1)]
        public void R6_9_Fewer_heroes_mean_more_shields(int heroCount, int shields)
        {
            Assert.That(CitadelShields.For(heroCount), Is.EqualTo(shields));
        }

        [Test]
        public void R6_6_A_creature_appearing_at_night_waits_for_the_next_night()
        {
            Game game = Road.Creature("1", World.Rampant, "b")
                .Event("renfort", new RustReachedTrigger(1), World.Appears("2", "e")).Start();

            game.EndDays(World.AllHeroes);

            Assert.That(RegionOf(game, "2"), Is.EqualTo("e"));
        }

        [Test]
        public void R6_7_Several_creatures_may_appear_in_the_same_region()
        {
            Game game = Road.Event("renforts", new RustReachedTrigger(1), World.Appears("1", "e"), World.Appears("2", "e")).Start();

            game.EndDays(World.AllHeroes);

            Assert.That(game.Snapshot().Creatures.Select(creature => creature.RegionId), Is.EqualTo(new[] { "e", "e" }));
        }

        [Test]
        public void R7_1_Creatures_move_before_rust_then_dawn()
        {
            Game game = Road.Creature("1", World.Rampant, "d").Start();
            game.EndDays(World.Lame, World.Archere, World.Tisseur);

            ActionResult result = game.Do(new EndDay(World.Player, World.Forgeron));

            Assert.That(result.Facts.Select(fact => fact.GetType()), Is.EqualTo(new[]
            {
                typeof(HeroDayEnded), typeof(NightFell), typeof(CreatureMoved), typeof(RustAdvanced), typeof(DayStarted)
            }));
        }

        private static string RegionOf(Game game, string key)
        {
            return game.Snapshot().Creatures.Single(creature => creature.Key == key).RegionId;
        }
    }
}
