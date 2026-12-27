using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class FileSaveStoreTests
    {
        private string _folder;
        private string _path;

        [SetUp]
        public void CreateFolder()
        {
            _folder = Path.Combine(Path.GetTempPath(), "veilleurs-" + Guid.NewGuid().ToString("N"));
            _path = Path.Combine(_folder, "partie.json");
        }

        [TearDown]
        public void RemoveFolder()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        [Test]
        public void A_saved_game_is_read_back_whole()
        {
            GameDefinition definition = new GameDataReader(ProjectFiles.DataFolder).Read("tutoriel").Definition;
            Game game = Game.Create(definition, new[] { "joueur-1" }, new SeededDice(ulong.MaxValue - 3));
            game.Execute(new EndDay("joueur-1", "lame"));
            FileSaveStore store = new FileSaveStore(_path);

            Assert.That(store.Save(game.Snapshot()), Is.True);
            Assert.That(store.Save(game.Snapshot()), Is.True);
            LoadedSave loaded = store.Load();

            Assert.That(loaded.Kind, Is.EqualTo(LoadedSaveKind.Found));
            Assert.That(loaded.State.DiceState, Is.EqualTo(ulong.MaxValue - 3));
            Assert.That(loaded.State.Heroes.Single(hero => hero.Id == "lame").DayEnded, Is.True);
            Assert.That(loaded.State.Fogs, Is.EqualTo(game.Snapshot().Fogs));
        }

        [Test]
        public void A_missing_save_is_not_an_error()
        {
            Assert.That(new FileSaveStore(_path).Load().Kind, Is.EqualTo(LoadedSaveKind.Missing));
        }

        [TestCase("{ pas du json")]
        [TestCase("{\"format\":999,\"state\":{}}")]
        [TestCase("{\"format\":1}")]
        public void A_damaged_or_unknown_save_is_reported_as_unreadable(string content)
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(_path, content);

            Assert.That(new FileSaveStore(_path).Load().Kind, Is.EqualTo(LoadedSaveKind.Unreadable));
        }

        [Test]
        public void A_save_that_cannot_be_written_is_reported()
        {
            Directory.CreateDirectory(_path);

            Assert.That(new FileSaveStore(_path).Save(new GameState()), Is.False);
        }
    }
}
