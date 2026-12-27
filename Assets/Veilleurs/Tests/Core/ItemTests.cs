using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class ItemTests
    {
        [Test]
        public void R9_1_and_R9_2_Picking_and_dropping_happen_in_the_region_for_free()
        {
            Game game = World.Line("a", "b").Item("fiole", "a").Start();

            game.Do(new PickItem(World.Player, World.Lame, "fiole"));
            Assert.That(game.Hero(World.Lame).Items, Is.EqualTo(new[] { "fiole" }));
            game.Move(World.Lame, "b");
            game.Do(new DropItem(World.Player, World.Lame, "fiole"));

            Assert.That(game.Snapshot().Items.Single().RegionId, Is.EqualTo("b"));
            Assert.That(game.Hero(World.Lame).Items, Is.Empty);
            Assert.That(game.Hero(World.Lame).Cycles, Is.EqualTo(5));
        }

        [Test]
        public void R9_2_An_item_elsewhere_or_not_carried_is_refused()
        {
            Game game = World.Line("a", "b").Item("fiole", "b").Start();

            game.AssertRefused(new PickItem(World.Player, World.Lame, "fiole"), Refusal.ItemNotHere);
            game.AssertRefused(new DropItem(World.Player, World.Lame, "fiole"), Refusal.ItemNotCarried);
            game.AssertRefused(new GiveItem(World.Player, World.Lame, "fiole", World.Archere), Refusal.ItemNotCarried);
        }

        [Test]
        public void R9_2_An_item_is_given_to_a_hero_of_the_same_region()
        {
            Game game = World.Line("a", "b").Item("fiole", "a").Start();
            game.Do(new PickItem(World.Player, World.Lame, "fiole"));
            game.Move(World.Forgeron, "b");

            game.AssertRefused(new GiveItem(World.Player, World.Lame, "fiole", World.Forgeron), Refusal.HeroNotHere);
            game.AssertRefused(new GiveItem(World.Player, World.Lame, "fiole", World.Lame), Refusal.HeroNotHere);
            game.Do(new GiveItem(World.Player, World.Lame, "fiole", World.Archere));

            Assert.That(game.Hero(World.Archere).Items, Is.EqualTo(new[] { "fiole" }));
        }

        [Test]
        public void R9_3_Items_do_not_move_during_a_fight_or_after_the_day()
        {
            Game game = World.Line("a", "b").Item("fiole", "a").Creature("cible", World.Rampant, "a").Start();
            game.Do(new PickItem(World.Player, World.Lame, "fiole"));
            game.EndDays(World.Archere);

            game.AssertRefused(new PickItem(World.Player, World.Archere, "fiole"), Refusal.DayEnded);
            game.AssertRefused(new GiveItem(World.Player, World.Lame, "fiole", World.Archere), Refusal.DayEnded);
            game.Attack(World.Lame);
            game.AssertRefused(new DropItem(World.Player, World.Lame, "fiole"), Refusal.FightInProgress);
        }
    }
}
