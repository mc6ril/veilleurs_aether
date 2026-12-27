using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class BreachTests
    {
        private static World TwoBreaches => World.Line("citadelle", "b", "c", "d").Breach("c").Breach("d");

        [Test]
        public void R14_1_and_R14_2_The_rumbling_breach_is_known_at_dawn_and_lets_a_creature_out_at_night()
        {
            Game game = TwoBreaches.Start(2, 1);
            Assert.That(game.Snapshot().RumblingBreach, Is.EqualTo("d"));
            game.EndDays(World.Lame, World.Archere, World.Tisseur);

            ActionResult result = game.Do(new EndDay(World.Player, World.Forgeron));

            Assert.That(result.Single<CreatureAppeared>().RegionId, Is.EqualTo("d"));
            Assert.That(result.Facts.Last(), Is.EqualTo(new BreachRumbled("c")));
            Assert.That(game.Snapshot().Creatures.Single().RegionId, Is.EqualTo("d"));
        }

        [Test]
        public void R14_3_A_drawn_breach_that_is_closed_gives_a_quiet_night()
        {
            Game game = TwoBreaches.StartingAt("d").Start(1, 2);
            game.Do(new CloseBreach(World.Player, World.Lame));
            game.EndDays(World.AllHeroes);
            Assert.That(game.Snapshot().RumblingBreach, Is.Null);
            Assert.That(game.Snapshot().Creatures.Count, Is.EqualTo(1));
        }

        [Test]
        public void R14_4_Closing_costs_Cycles_and_silences_the_breach()
        {
            Game game = TwoBreaches.StartingAt("d").Start(2);

            ActionResult result = game.Do(new CloseBreach(World.Player, World.Lame));

            Assert.That(result.Facts, Does.Contain(new BreachClosed(World.Lame, "d")));
            Assert.That(game.Hero(World.Lame).Cycles, Is.EqualTo(3));
            Assert.That(game.Snapshot().OpenBreaches, Is.EqualTo(new[] { "c" }));
            Assert.That(game.Snapshot().RumblingBreach, Is.Null);
            game.AssertRefused(new CloseBreach(World.Player, World.Archere), Refusal.NoBreachHere);
        }

        [Test]
        public void R14_4_Closing_may_use_overtime()
        {
            Game game = World.Line("citadelle", "b").Breach("b", 7).StartingAt("b").Start(1);

            game.Do(new CloseBreach(World.Player, World.Lame));

            Assert.That(game.Hero(World.Lame).Willpower, Is.EqualTo(5));
        }

        [Test]
        public void R14_5_A_creature_in_the_region_prevents_closing()
        {
            Game game = TwoBreaches.StartingAt("d").Creature("garde", World.Rampant, "d", immobile: true).Start(2);

            game.AssertRefused(new CloseBreach(World.Player, World.Lame), Refusal.BreachGuarded);
        }

        [Test]
        public void R10_2_and_R10_9_Closing_a_breach_can_weaken_a_creature()
        {
            Game game = World.Line("citadelle", "b").Breach("b").Creature("cible", World.Sentinelle, "citadelle", immobile: true)
                .StartingAt("b").Event("refermee", new BreachClosedTrigger("b"), new CreatureWeakens("cible", 3))
                .Start(1, 1, 1, 1, 8, 7);

            ActionResult result = game.Do(new CloseBreach(World.Player, World.Lame));
            Assert.That(result.Facts, Does.Contain(new CreatureForceChanged("cible", -3, 2)));

            game.EndDays(World.Archere, World.Tisseur, World.Forgeron);
            game.Move(World.Lame, "citadelle");
            ActionResult fight = game.Attack(World.Lame);
            Assert.That(fight.Single<RoundResolved>().CreatureScore, Is.EqualTo(10));
        }

        [Test]
        public void R10_10_An_event_can_give_the_victory()
        {
            Game game = World.Line("a").Creature("cible", World.Rampant, "a")
                .Event("fin", new CreatureDefeatedTrigger("cible", null), new HeroesWin()).Rust(11).Start(99, 1, 1, 1, 1);
            game.EndDays(World.Archere, World.Tisseur, World.Forgeron);

            ActionResult result = game.Attack(World.Lame);

            Assert.That(game.Snapshot().Status, Is.EqualTo(GameStatus.Won));
            Assert.That(result.Facts.Last(), Is.InstanceOf<GameWon>());
        }
    }
}
