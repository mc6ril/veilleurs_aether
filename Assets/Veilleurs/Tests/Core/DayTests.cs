using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class DayTests
    {
        private static readonly string[] LongRoad = { "a", "b", "c", "d", "e", "f", "g", "h", "i", "j", "k" };

        [Test]
        public void R3_1_A_hero_starts_the_day_with_six_cycles()
        {
            Assert.That(World.Line("a", "b").Start().Hero(World.Lame).Cycles, Is.EqualTo(6));
        }

        [Test]
        public void R3_2_Heroes_act_in_any_order_as_often_as_they_like()
        {
            Game game = World.Line("a", "b", "c").Start();

            game.Move(World.Lame, "b");
            game.Move(World.Archere, "b");
            game.Move(World.Lame, "c");

            Assert.That(game.Hero(World.Lame).Cycles, Is.EqualTo(4));
        }

        [Test]
        public void R3_3_An_extra_cycle_costs_two_willpower()
        {
            Game game = World.Line(LongRoad).Start();
            game.Move(World.Lame, "g");

            game.Move(World.Lame, "h");

            Assert.That(game.Hero(World.Lame).RegionId, Is.EqualTo("h"));
            Assert.That(game.Hero(World.Lame).Willpower, Is.EqualTo(5));
            Assert.That(game.Hero(World.Lame).OvertimeUsed, Is.EqualTo(1));
        }

        [Test]
        public void R3_3_Extra_cycles_only_serve_a_neighbouring_region()
        {
            Game game = World.Line(LongRoad).Start();
            game.Move(World.Lame, "g");

            game.AssertRefused(new MoveHero(World.Player, World.Lame, "i"), Refusal.NotEnoughCycles);
        }

        [Test]
        public void R3_4_and_R3_6_The_day_ends_when_an_extra_cycle_would_drop_the_hero()
        {
            Game game = World.Line(LongRoad).Start();
            game.Move(World.Lame, "g");
            game.Move(World.Lame, "h");
            game.Move(World.Lame, "i");
            Assert.That(game.Hero(World.Lame).DayEnded, Is.False);

            ActionResult last = game.Move(World.Lame, "j");

            Assert.That(game.Hero(World.Lame).Willpower, Is.EqualTo(1));
            Assert.That(last.Single<HeroDayEnded>().HeroId, Is.EqualTo(World.Lame));
            game.AssertRefused(new MoveHero(World.Player, World.Lame, "k"), Refusal.DayEnded);
        }

        [Test]
        public void R3_5_A_hero_whose_day_is_over_no_longer_acts()
        {
            Game game = World.Line("a", "b").Start();

            game.EndDays(World.Lame);

            game.AssertRefused(new MoveHero(World.Player, World.Lame, "b"), Refusal.DayEnded);
        }

        [Test]
        public void R3_7_Night_falls_when_every_day_is_over()
        {
            Game game = World.Line("a", "b").Start();
            game.EndDays(World.Lame, World.Archere, World.Tisseur);
            Assert.That(game.Snapshot().Day, Is.EqualTo(1));

            ActionResult result = game.Do(new EndDay(World.Player, World.Forgeron));

            Assert.That(result.Facts.OfType<NightFell>().Count(), Is.EqualTo(1));
            Assert.That(game.Snapshot().Day, Is.EqualTo(2));
        }

        [Test]
        public void R7_1_and_R7_2_Dawn_restores_cycles_but_not_willpower()
        {
            Game game = World.Line(LongRoad).Start();
            game.Move(World.Lame, "g");
            game.Move(World.Lame, "h");

            game.EndDays(World.AllHeroes);

            HeroState lame = game.Hero(World.Lame);
            Assert.That((lame.Cycles, lame.OvertimeUsed, lame.DayEnded, lame.Willpower), Is.EqualTo((6, 0, false, 5)));
        }

        [Test]
        public void R3_8_A_refused_action_changes_nothing()
        {
            Game game = World.Line("a", "b").Start();

            game.AssertRefused(new MoveHero(World.Player, World.Lame, "a"), Refusal.AlreadyThere);

            Assert.That(game.Hero(World.Lame).Cycles, Is.EqualTo(6));
        }

        [Test]
        public void Facts_are_numbered_without_gaps()
        {
            Game game = World.Line("a", "b", "c").Start();

            ActionResult first = game.Move(World.Lame, "b");
            ActionResult second = game.Move(World.Lame, "c");

            Assert.That(second.FirstFactNumber, Is.EqualTo(first.FirstFactNumber + first.Facts.Count));
        }

        [Test]
        public void The_snapshot_is_a_copy()
        {
            Game game = World.Line("a", "b").Start();

            game.Snapshot().Heroes[0].Willpower = 99;

            Assert.That(game.Snapshot().Heroes[0].Willpower, Is.EqualTo(7));
        }
    }
}
