using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class RustTests
    {
        [Test]
        public void R8_1_The_chronicle_sets_the_starting_rust()
        {
            Assert.That(World.Line("a", "b").Rust(3).Start().Snapshot().Rust, Is.EqualTo(3));
        }

        [Test]
        public void R8_2_Events_of_a_step_come_before_the_next_step()
        {
            Game game = World.Line("a", "b").Creature("cible", World.Rampant, "a")
                .Event("un", new RustReachedTrigger(1), new ObjectiveChanges("nouveau")).Start(99, 1, 1, 1, 1);
            game.EndDays(World.Archere, World.Tisseur, World.Forgeron);

            ActionResult defeat = game.Attack(World.Lame);
            ActionResult night = game.Do(new EndDay(World.Player, World.Lame));

            Assert.That(defeat.Facts.Concat(night.Facts).Where(fact => fact is RustAdvanced || fact is EventTriggered).Select(fact => fact.GetType()),
                Is.EqualTo(new[] { typeof(RustAdvanced), typeof(EventTriggered), typeof(RustAdvanced) }));
        }

        [Test]
        public void R8_3_The_game_is_lost_when_rust_reaches_its_limit_at_night()
        {
            Game game = World.Line("a", "b").Rust(11).Start();
            game.EndDays(World.Lame, World.Archere, World.Tisseur);

            ActionResult result = game.Do(new EndDay(World.Player, World.Forgeron));

            Assert.That(game.Snapshot().Status, Is.EqualTo(GameStatus.Lost));
            Assert.That(result.Facts.Last(), Is.InstanceOf<GameLost>());
            game.AssertRefused(new MoveHero(World.Player, World.Lame, "b"), Refusal.GameOver);
        }

        [Test]
        public void R8_3_The_game_can_be_lost_during_the_day()
        {
            Game game = World.Line("a", "b").Rust(11).Creature("cible", World.Rampant, "a").Start(99, 1, 1, 1, 1);
            game.EndDays(World.Archere, World.Tisseur, World.Forgeron);

            ActionResult result = game.Attack(World.Lame);

            Assert.That(game.Snapshot().Status, Is.EqualTo(GameStatus.Lost));
            Assert.That(result.Facts.OfType<RewardShared>(), Is.Empty);
        }

        [Test]
        public void R5_13_A_defeat_triggers_its_events_then_advances_rust()
        {
            Game game = World.Line("a", "b").Creature("cible", World.Rampant, "a")
                .Event("mort", new CreatureDefeatedTrigger("cible", null), new ItemAppears("carte", "a"))
                .Start(99, 1, 1, 1, 1);
            game.EndDays(World.Archere, World.Tisseur, World.Forgeron);

            ActionResult result = game.Attack(World.Lame);

            Assert.That(result.Facts.Where(fact => fact is CreatureDefeated || fact is EventTriggered || fact is RustAdvanced || fact is RewardShared)
                .Select(fact => fact.GetType()),
                Is.EqualTo(new[] { typeof(CreatureDefeated), typeof(EventTriggered), typeof(RustAdvanced), typeof(RewardShared) }));
        }
    }
}
