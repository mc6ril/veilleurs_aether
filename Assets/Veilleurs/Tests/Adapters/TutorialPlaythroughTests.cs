using System.Linq;
using NUnit.Framework;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class TutorialPlaythroughTests
    {
        private const int MaximumActions = 2000;

        private readonly GameDefinition _definition = new GameDataReader(ProjectFiles.DataFolder).Read("tutoriel").Definition;

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void The_tutorial_is_won_from_start_to_finish(int playerCount)
        {
            string[] players = Enumerable.Range(1, playerCount).Select(number => "joueur-" + number).ToArray();
            Arbiter arbiter = new Arbiter(Game.Create(_definition, players, new SeededDice(2026)), new MemorySaveStore());

            GameState end = Play(arbiter);

            Assert.That(end.Status, Is.EqualTo(GameStatus.Won));
            Assert.That(end.TriggeredEvents, Is.SupersetOf(_definition.Chronicle.Events
                .Where(item => !(item.Trigger is RustReachedTrigger) && !IsOptional(item)).Select(item => item.Id)));
        }

        [Test]
        public void The_tutorial_is_won_by_curious_players_who_stop_at_the_fogs_they_pass()
        {
            BotStyle curious = new BotStyle("curieux", 0, 3, false, 2, true);

            GameState end = Play(new Arbiter(Game.Create(_definition, new[] { "joueur-1" }, new SeededDice(2026)), new MemorySaveStore()), curious);

            Assert.That(end.Status, Is.EqualTo(GameStatus.Won));
            Assert.That(end.TriggeredEvents, Does.Contain("traces").Or.Contain("embuscade"));
        }

        [Test]
        public void The_tutorial_goes_on_identically_when_reloaded_after_every_action()
        {
            string[] players = { "joueur-1" };
            GameState expected = Play(new Arbiter(Game.Create(_definition, players, new SeededDice(7)), new MemorySaveStore()));

            MemorySaveStore store = new MemorySaveStore { State = Game.Create(_definition, players, new SeededDice(7)).Snapshot() };
            TutorialBot bot = CreateBot();
            for (int count = 0; store.State.Status == GameStatus.InProgress && count < MaximumActions; count++)
            {
                GameState saved = store.State;
                new Arbiter(Game.Restore(_definition, saved, new SeededDice(saved.DiceState)), store).Handle(bot.Next(saved));
            }

            Assert.That(store.State.NextFactNumber, Is.EqualTo(expected.NextFactNumber));
            Assert.That((store.State.Status, store.State.Day, store.State.Rust), Is.EqualTo((expected.Status, expected.Day, expected.Rust)));
        }

        private static bool IsOptional(EventDefinition item)
        {
            return item.Trigger is FogRevealedTrigger && item.Effects.Count == 0;
        }

        private TutorialBot CreateBot(BotStyle style = null)
        {
            return new TutorialBot(_definition, style ?? new BotStyle("prudent", 0, 3, false, 2), 1);
        }

        private GameState Play(Arbiter arbiter, BotStyle style = null)
        {
            TutorialBot bot = CreateBot(style);
            GameState state = arbiter.Current().State;
            for (int count = 0; state.Status == GameStatus.InProgress && count < MaximumActions; count++)
            {
                GameUpdate update = arbiter.Handle(bot.Next(state));
                Assert.That(update.Refusal, Is.EqualTo(Refusal.None));
                state = update.State;
            }

            return state;
        }
    }
}
