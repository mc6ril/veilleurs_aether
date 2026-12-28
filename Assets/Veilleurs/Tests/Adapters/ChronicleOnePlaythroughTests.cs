using System.Linq;
using NUnit.Framework;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class ChronicleOnePlaythroughTests
    {
        private const int MaximumActions = 3000;
        private const ulong Seed = 2027;

        private readonly GameData _data = new GameDataReader(ProjectFiles.DataFolder).Read("chronique-1");

        [TestCase(1)]
        [TestCase(4)]
        public void The_first_chronicle_is_won_from_start_to_finish(int playerCount)
        {
            string[] players = Enumerable.Range(1, playerCount).Select(number => "joueur-" + number).ToArray();
            Arbiter arbiter = new Arbiter(Game.Create(_data.Definition, players, new SeededDice(Seed)), new MemorySaveStore());
            ChronicleOneBot bot = CreateBot(3);
            GameState state = arbiter.Current().State;

            for (int count = 0; state.Status == GameStatus.InProgress && count < MaximumActions; count++)
            {
                GameUpdate update = arbiter.Handle(bot.Next(state));
                Assert.That(update.Refusal, Is.EqualTo(Refusal.None));
                state = update.State;
            }

            Assert.That(state.Status, Is.EqualTo(GameStatus.Won));
            Assert.That(state.TriggeredEvents, Is.SupersetOf(new[] { "edric", "breche-jardins", "breche-desert", "premiere-vaincue" }));
        }

        [Test]
        public void The_first_chronicle_is_playable_from_the_screen()
        {
            MemorySaveStore store = new MemorySaveStore();
            IGameScreen screen = new GameLauncher(_data, store, () => Seed).NewGame();
            ScreenPlayer player = new ScreenPlayer(screen);
            ChronicleOneBot bot = CreateBot(3);
            player.ReadEverything();
            GameState state = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(Seed)).PublicSnapshot();

            for (int count = 0; screen.View.End == GameEnd.None && count < MaximumActions; count++)
            {
                player.Play(bot.Next(state));
                player.ReadEverything();
                state = store.State;
            }

            Assert.That(screen.View.End, Is.EqualTo(GameEnd.Victory));
        }

        [Test]
        public void The_quest_shows_where_to_go()
        {
            IGameScreen screen = new GameLauncher(_data, new MemorySaveStore(), () => 1).NewGame();

            Assert.That(screen.View.Regions.Where(region => region.IsObjective).Select(region => region.Id), Is.EquivalentTo(new[] { "port", "sanctuaire" }));
        }

        [Test]
        public void The_rust_track_announces_the_events_to_come()
        {
            IGameScreen screen = new GameLauncher(_data, new MemorySaveStore(), () => 1).NewGame();

            Assert.That(screen.View.RustEvents, Is.Not.Empty.And.All.LessThan(screen.View.RustLimit));
        }

        private ChronicleOneBot CreateBot(int breachesToClose)
        {
            return new ChronicleOneBot(_data.Definition, new BotStyle("acharné", 0, 0, true, 2, true), breachesToClose, 1);
        }
    }
}
