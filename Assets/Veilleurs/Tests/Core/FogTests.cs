using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class FogTests
    {
        [Test]
        public void R11_1_The_players_see_where_the_fog_is()
        {
            Game game = World.Line("a", "b").Fog("b", new HeroGainsWillpower(3)).Start();

            Assert.That(game.Snapshot().Fogs, Is.EqualTo(new[] { "b" }));
        }

        [Test]
        public void R11_2_Crossing_the_fog_does_not_reveal_it()
        {
            Game game = World.Line("a", "b", "c").Fog("b", new HeroGainsWillpower(3)).Start();

            game.Move(World.Lame, "c");

            Assert.That(game.Snapshot().Fogs, Is.EqualTo(new[] { "b" }));
            Assert.That(game.Hero(World.Lame).Willpower, Is.EqualTo(7));
        }

        [Test]
        public void R11_2_and_R11_3_Stopping_in_the_fog_applies_its_effect_and_removes_it()
        {
            Game game = World.Line("a", "b").Fog("b", new HeroGainsWillpower(3), new HeroGainsForce(1), new HeroReceivesItem("fiole")).Start();

            ActionResult result = game.Move(World.Lame, "b");

            HeroState lame = game.Hero(World.Lame);
            Assert.That((lame.Willpower, lame.Force, lame.Cycles), Is.EqualTo((10, 3, 5)));
            Assert.That(lame.Items, Is.EqualTo(new[] { "fiole" }));
            Assert.That(game.Snapshot().Fogs, Is.Empty);
            Assert.That(result.Single<FogRevealed>().RegionId, Is.EqualTo("b"));
        }

        [Test]
        public void R11_4_A_fog_may_trigger_an_event()
        {
            Game game = World.Line("a", "b").Fog("b")
                .Event("decouverte", new FogRevealedTrigger("b"), new ItemAppears("carte", "a")).Start();

            game.Move(World.Lame, "b");

            Assert.That(game.Snapshot().Items.Single().ItemId, Is.EqualTo("carte"));
        }

        [Test]
        public void R11_6_A_creature_hides_in_the_fog_without_starting_a_fight()
        {
            Game game = World.Line("a", "b").Creature("deja", World.Rampant, "b").Fog("b", World.Appears("cachee", "b")).Start();

            game.Move(World.Lame, "b");

            Assert.That(game.Snapshot().Creatures.Count, Is.EqualTo(2));
            Assert.That(game.Snapshot().Fight, Is.Null);
        }

        [Test]
        public void R11_8_A_creature_hidden_by_the_fog_cannot_be_attacked_from_afar()
        {
            Game game = World.Line("a", "b", "c").Fog("b").Creature("cache", World.Rampant, "b").Start(2, 2, 2, 1, 1);

            game.AssertRefused(new StartFight(World.Player, World.Archere, "cache"), Refusal.UnknownCreature);
            game.Move(World.Archere, "b");

            Assert.That(game.Do(new StartFight(World.Player, World.Archere, "cache")).Refusal, Is.EqualTo(Refusal.None));
        }
    }
}
