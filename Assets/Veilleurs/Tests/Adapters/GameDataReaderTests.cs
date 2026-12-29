using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    [TestFixture("tutoriel")]
    [TestFixture("chronique-1")]
    public sealed class GameDataReaderTests
    {
        private readonly string _chronicleId;
        private readonly GameData _data;

        public GameDataReaderTests(string chronicleId)
        {
            _chronicleId = chronicleId;
            _data = new GameDataReader(ProjectFiles.DataFolder).Read(chronicleId);
        }

        [Test]
        public void The_data_is_sound()
        {
            Assert.That(new DefinitionCheck(_data.Definition).Problems(), Is.Empty);
        }

        [Test]
        public void R5_1_Only_the_Archere_attacks_from_afar()
        {
            string[] ranged = _data.Definition.Heroes.Where(hero => hero.Range == HeroRange.Ranged).Select(hero => hero.Id).ToArray();

            Assert.That(ranged, Is.EqualTo(new[] { "archere" }));
        }

        [Test]
        public void R8_1_The_Rust_starts_at_one_so_that_it_matches_the_day()
        {
            Assert.That(_data.Definition.Chronicle.RustStart, Is.EqualTo(1));
        }

        [Test]
        public void R13_1_A_well_gives_three_willpower()
        {
            Assert.That(_data.Definition.Chronicle.Wells.Select(well => well.Willpower), Is.All.EqualTo(3));
        }

        [Test]
        public void Every_region_has_two_accesses()
        {
            string[] deadEnds = _data.Definition.Regions.Where(region => region.Neighbors.Count < 2).Select(region => region.Id).ToArray();

            Assert.That(deadEnds, Is.Empty);
        }

        [Test]
        public void Everything_shown_has_a_text()
        {
            ChronicleDefinition chronicle = _data.Definition.Chronicle;
            OfferDefinition[] offers = chronicle.Merchants.SelectMany(merchant => merchant.Offers).ToArray();
            Effect[] effects = chronicle.Events.SelectMany(item => item.Effects).Concat(chronicle.Fogs.SelectMany(fog => fog.Effects)).ToArray();

            Assert.That(_data.Definition.Regions.Select(region => region.Id).Except(_data.Texts.Regions.Keys), Is.Empty);
            Assert.That(_data.Definition.Heroes.Select(hero => hero.Id).Except(_data.Texts.Heroes.Keys), Is.Empty);
            Assert.That(_data.Definition.Creatures.Select(creature => creature.Id).Except(_data.Texts.Creatures.Keys), Is.Empty);
            Assert.That(chronicle.Events.Where(item => item.Effects.Any(effect => !(effect is HeroEffect) && !(effect is HeroesWin))).Select(item => item.Id).Except(_data.Texts.Events.Keys), Is.Empty);
            Assert.That(offers.Select(offer => offer.Id).Except(_data.Texts.Offers.Keys), Is.Empty);
            Assert.That(effects.OfType<ObjectiveChanges>().Select(effect => effect.ObjectiveId).Append(chronicle.ObjectiveId)
                .Except(_data.Texts.Objectives.Keys), Is.Empty);
            Assert.That(chronicle.Items.Select(item => item.ItemId)
                .Concat(effects.OfType<ItemAppears>().Select(effect => effect.ItemId))
                .Concat(effects.OfType<HeroReceivesItem>().Select(effect => effect.ItemId))
                .Except(_data.Texts.Items.Keys), Is.Empty);
        }

        [Test]
        public void Every_region_has_a_place_on_the_screen()
        {
            Assert.That(_data.Layout.Select(region => region.Id), Is.EquivalentTo(_data.Definition.Regions.Select(region => region.Id)));
            Assert.That(_data.Layout.Select(region => (region.X, region.Y)).Distinct().Count(), Is.EqualTo(_data.Layout.Count));
        }

        [Test]
        public void Every_text_belongs_to_the_story()
        {
            ChronicleDefinition chronicle = _data.Definition.Chronicle;

            Assert.That(_data.Texts.Events.Keys.Except(chronicle.Events.Select(item => item.Id)), Is.Empty);
            Assert.That(_data.Texts.Objectives.Values.SelectMany(objective => objective.Regions).Except(_data.Definition.Regions.Select(region => region.Id)), Is.Empty);
        }

        [TestCase("creatures.json", "\"dice\"", "\"dise\"")]
        [TestCase("heros.json", "\"Melee\"", "\"Mele\"")]
        [TestCase("chronique.json", "\"type\": \"RustReached\"", "\"type\": \"RustReach\"")]
        public void A_typing_mistake_stops_the_reading_and_names_the_file(string file, string before, string after)
        {
            string copy = Path.Combine(Path.GetTempPath(), "veilleurs-" + Guid.NewGuid().ToString("N"));
            try
            {
                foreach (string source in Directory.GetFiles(ProjectFiles.DataFolder, "*.json", SearchOption.AllDirectories))
                {
                    string target = Path.Combine(copy, source.Substring(ProjectFiles.DataFolder.Length + 1));
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.Copy(source, target);
                }

                string path = Path.Combine(copy, file == "heros.json" ? file : Path.Combine(_chronicleId, file));
                string content = File.ReadAllText(path);
                Assert.That(content, Does.Contain(before));
                File.WriteAllText(path, content.Replace(before, after));

                Assert.That(() => new GameDataReader(copy).Read(_chronicleId),
                    Throws.InstanceOf<GameDataException>().With.Message.Contains(Path.GetFileName(file)));
            }
            finally
            {
                Directory.Delete(copy, true);
            }
        }
    }
}
