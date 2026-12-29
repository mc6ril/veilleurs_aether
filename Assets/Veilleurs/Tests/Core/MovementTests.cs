using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class MovementTests
    {
        [Test]
        public void R4_2_Entering_a_region_costs_its_entry_cost()
        {
            Game game = World.Line("a", "b", "c").Cost("b", 2).Start();

            game.Move(World.Lame, "b");

            Assert.That(game.Hero(World.Lame).RegionId, Is.EqualTo("b"));
            Assert.That(game.Hero(World.Lame).Cycles, Is.EqualTo(4));
        }

        [Test]
        public void R4_3_A_distant_target_uses_the_cheapest_path()
        {
            Game game = World.Line("a", "b", "z").Cost("b", 4).Path("a", "c", "d", "z").Start();

            ActionResult result = game.Move(World.Lame, "z");

            Assert.That(result.Facts.OfType<HeroMoved>().Select(move => move.ToRegionId), Is.EqualTo(new[] { "c", "d", "z" }));
        }

        [Test]
        public void R4_3_The_hero_stops_when_normal_cycles_run_out()
        {
            Game game = World.Line("a", "b", "c", "d", "e", "f", "g", "h").Start();

            game.Move(World.Lame, "h");

            Assert.That(game.Hero(World.Lame).RegionId, Is.EqualTo("g"));
            Assert.That(game.Hero(World.Lame).OvertimeUsed, Is.EqualTo(0));
        }

        [Test]
        public void R4_3_A_hero_does_not_enter_a_distant_path_it_cannot_afford()
        {
            Game game = World.Line("a", "b", "c", "d").Cost("b", 5).Cost("c", 2).Start();

            game.Move(World.Lame, "d");

            Assert.That(game.Hero(World.Lame).RegionId, Is.EqualTo("b"));
            Assert.That(game.Hero(World.Lame).Cycles, Is.EqualTo(1));
        }

        [Test]
        public void R4_5_Heroes_share_a_region()
        {
            Game game = World.Line("a", "b").Start();

            game.Move(World.Lame, "b");
            game.Move(World.Archere, "b");

            Assert.That(game.Hero(World.Archere).RegionId, Is.EqualTo(game.Hero(World.Lame).RegionId));
        }

        [Test]
        public void R4_1_An_unknown_or_current_region_is_refused()
        {
            Game game = World.Line("a", "b").Start();

            game.AssertRefused(new MoveHero(World.Player, World.Lame, "inconnue"), Refusal.UnknownRegion);
            game.AssertRefused(new MoveHero(World.Player, World.Lame, "a"), Refusal.AlreadyThere);
        }

        [Test]
        public void R4_8_A_hero_remembers_every_region_he_goes_through_once()
        {
            Game game = World.Line("a", "b", "c").Start();
            game.Move(World.Lame, "c");
            game.Move(World.Lame, "b");

            Assert.That(game.Hero(World.Lame).VisitedRegions, Is.EqualTo(new[] { "b", "c" }));
        }
    }
}
