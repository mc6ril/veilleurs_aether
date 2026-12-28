using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class CompanionTests
    {
        [Test]
        public void R15_1_A_companion_follows_the_hero_who_takes_him()
        {
            Game game = World.Line("a", "b").Companion("edric", "a").Start();
            game.Do(new PickItem(World.Player, World.Lame, "edric"));

            game.Move(World.Lame, "b");

            Assert.That(ItemPlace.RegionOf(game.Snapshot(), "edric"), Is.EqualTo("b"));
            Assert.That(game.Hero(World.Lame).Cycles, Is.EqualTo(5));
        }

        [TestCase(2, 5)]
        [TestCase(9, 5)]
        [TestCase(0, 3)]
        public void R15_2_A_companion_makes_a_breach_cheaper_but_never_free(int discount, int cyclesLeft)
        {
            Game game = World.Line("a", "b").Companion("edric", "a", discount).Breach("a").Start(1);

            game.Do(new CloseBreach(World.Player, World.Lame));

            Assert.That(game.Hero(World.Lame).Cycles, Is.EqualTo(cyclesLeft));
        }

        [Test]
        public void R15_3_A_companion_left_alone_flees_to_the_citadel_when_a_creature_joins_him()
        {
            Game game = World.Line("a", "b", "c", "d").Companion("edric", "b").Creature("cible", World.Rampant, "c").Start();
            game.EndDays(World.Lame, World.Archere, World.Tisseur);

            ActionResult result = game.Do(new EndDay(World.Player, World.Forgeron));

            Assert.That(result.Single<CompanionFled>(), Is.EqualTo(new CompanionFled("edric", "b")));
            Assert.That(ItemPlace.RegionOf(game.Snapshot(), "edric"), Is.EqualTo("a"));
        }

        [Test]
        public void R15_3_A_hero_nearby_keeps_a_companion_safe()
        {
            Game game = World.Line("a", "b", "c", "d").StartingAt("b").Companion("edric", "b").Creature("cible", World.Rampant, "c").Start();

            game.EndDays(World.AllHeroes);

            Assert.That(ItemPlace.RegionOf(game.Snapshot(), "edric"), Is.EqualTo("b"));
        }

        [Test]
        public void R15_3_A_companion_far_from_creatures_stays()
        {
            Game game = World.Line("a", "b", "c", "d").Companion("edric", "b").Creature("cible", World.Rampant, "d").Start();

            game.EndDays(World.AllHeroes);

            Assert.That(ItemPlace.RegionOf(game.Snapshot(), "edric"), Is.EqualTo("b"));
        }

        [Test]
        public void R10_2_Two_items_in_the_same_region_trigger_for_the_hero_who_brings_the_first()
        {
            Game game = World.Line("a", "b", "c").Item("carnet", "a").Companion("edric", "b")
                .Event("rencontre", new ItemsMetTrigger("carnet", "edric"), new HeroDeliversItem("carnet"), new HeroGainsForce(1)).Start();
            game.Do(new PickItem(World.Player, World.Lame, "carnet"));

            game.Move(World.Lame, "c");

            Assert.That(game.Hero(World.Lame).RegionId, Is.EqualTo("b"));
            Assert.That(game.Hero(World.Lame).Force, Is.EqualTo(3));
            Assert.That(game.Hero(World.Lame).Items, Is.Empty);
        }

        [Test]
        public void R10_2_Two_items_meet_as_soon_as_the_first_is_picked()
        {
            Game game = World.Line("a").Item("carnet", "a").Companion("edric", "a")
                .Event("rencontre", new ItemsMetTrigger("carnet", "edric")).Start();

            game.Do(new PickItem(World.Player, World.Lame, "carnet"));

            Assert.That(game.Snapshot().TriggeredEvents.Single(), Is.EqualTo("rencontre"));
        }
    }
}
