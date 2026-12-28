using System.Linq;
using NUnit.Framework;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class CitadelScreenTests
    {
        private readonly GameData _data = new GameDataReader(ProjectFiles.DataFolder).Read("chronique-1");

        [Test]
        public void R6_5_The_remaining_shields_are_shown_on_the_citadel()
        {
            Assert.That(ScreenWith(0).View.Regions.Single(region => region.Id == "citadelle").Sites.Single(), Is.EqualTo(new SiteView("bouclier", "1", null, string.Empty)));
        }

        [Test]
        public void R6_10_The_player_is_warned_before_the_fatal_night()
        {
            IGameScreen screen = ScreenWith(2);

            Assert.That(screen.View.Regions.Single(region => region.Id == "citadelle").Sites.Single().Kind, Is.EqualTo("bouclier-danger"));
            Assert.That(screen.View.Regions.SelectMany(region => region.Details.Split('\n')).Count(line => line.Contains("la partie est perdue !")), Is.EqualTo(1));
        }

        [Test]
        public void R6_10_The_end_tells_that_the_citadel_has_fallen()
        {
            IGameScreen screen = ScreenWith(2);
            ScreenPlayer player = new ScreenPlayer(screen);
            player.ReadEverything();

            foreach (string hero in screen.View.Heroes.Select(hero => hero.Id).ToList())
            {
                player.Play(new EndDay("joueur-1", hero));
            }

            player.ReadEverything();
            Assert.That(screen.View.End, Is.EqualTo(GameEnd.Defeat));
            Assert.That(screen.View.EndText, Is.EqualTo(_data.Texts.CitadelLost));
        }

        private IGameScreen ScreenWith(int intruders)
        {
            GameState state = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(1)).Snapshot();
            RegionDefinition citadel = _data.Definition.Regions.Single(region => region.Id == "citadelle");
            state.Creatures.AddRange(citadel.Neighbors.Take(intruders).Select(id => new CreatureState { Key = "intrus-" + id, DefinitionId = "rampant", RegionId = id, Willpower = 8 }));
            return new GameLauncher(_data, new MemorySaveStore { State = state }, () => 1).Resume();
        }
    }
}
