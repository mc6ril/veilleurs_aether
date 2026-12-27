using System.Collections.Generic;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class ArbiterTests
    {
        [Test]
        public void An_accepted_action_is_saved_with_its_dice()
        {
            RecordingSaveStore store = new RecordingSaveStore(true);
            Arbiter arbiter = CreateArbiter(store);

            GameUpdate update = arbiter.Handle(new MoveHero(World.Player, World.Lame, "b"));

            Assert.That(update.IsSaved, Is.True);
            Assert.That(store.Saved[0].DiceState, Is.EqualTo(5));
            Assert.That(update.State.DiceState, Is.EqualTo(0));
            Assert.That(update.State.Heroes[0].RegionId, Is.EqualTo("b"));
        }

        [Test]
        public void A_refused_action_is_not_saved()
        {
            RecordingSaveStore store = new RecordingSaveStore(true);

            GameUpdate update = CreateArbiter(store).Handle(new MoveHero(World.Player, World.Lame, "a"));

            Assert.That(update.Refusal, Is.EqualTo(Refusal.AlreadyThere));
            Assert.That(store.Saved, Is.Empty);
        }

        [Test]
        public void A_failed_save_is_reported_without_stopping_the_game()
        {
            GameUpdate update = CreateArbiter(new RecordingSaveStore(false)).Handle(new MoveHero(World.Player, World.Lame, "b"));

            Assert.That(update.IsSaved, Is.False);
            Assert.That(update.Refusal, Is.EqualTo(Refusal.None));
        }

        private static Arbiter CreateArbiter(ISaveStore store)
        {
            return new Arbiter(Game.Create(World.Line("a", "b").Definition(), new[] { World.Player }, new SeededDice(5)), store);
        }

        private sealed class RecordingSaveStore : ISaveStore
        {
            private readonly bool _succeeds;

            public RecordingSaveStore(bool succeeds)
            {
                _succeeds = succeeds;
            }

            public List<GameState> Saved { get; } = new List<GameState>();

            public bool Save(GameState state)
            {
                Saved.Add(state);
                return _succeeds;
            }

            public LoadedSave Load()
            {
                return new LoadedSave(LoadedSaveKind.Missing, null);
            }
        }
    }
}
