using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class RestoreTests
    {
        [Test]
        public void A_game_restored_during_a_fight_goes_on_identically()
        {
            GameDefinition definition = World.Line("a", "b").Creature("cible", World.Sentinelle, "a").Definition();
            Game original = Game.Create(definition, new[] { World.Player }, new SeededDice(5));
            original.Attack(World.Lame);
            original.Join(World.Archere);
            original.Join(World.Tisseur);
            original.Join(World.Forgeron);
            GameState saved = original.Snapshot();

            Game restored = Game.Restore(definition, saved, new SeededDice(saved.DiceState));

            KeepDice action = new KeepDice(World.Player, World.Tisseur);
            Assert.That(restored.Execute(action).Facts.Select(fact => fact.ToString()),
                Is.EqualTo(original.Execute(action).Facts.Select(fact => fact.ToString())));
            Assert.That(restored.Snapshot().DiceState, Is.EqualTo(original.Snapshot().DiceState));
        }

        [Test]
        public void A_save_of_another_chronicle_or_version_is_refused()
        {
            GameDefinition definition = World.Line("a", "b").Definition();
            GameState saved = World.Line("a", "b").Start().Snapshot();
            saved.ChronicleVersion = 99;

            Assert.That(() => Game.Restore(definition, saved, new SeededDice(1)), Throws.ArgumentException);
        }

        [Test]
        public void The_shared_state_hides_the_dice()
        {
            Game game = Game.Create(World.Line("a", "b").Definition(), new[] { World.Player }, new SeededDice(5));

            Assert.That(game.Snapshot().DiceState, Is.EqualTo(5));
            Assert.That(game.PublicSnapshot().DiceState, Is.EqualTo(0));
        }
    }
}
