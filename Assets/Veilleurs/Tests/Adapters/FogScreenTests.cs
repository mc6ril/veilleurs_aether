using System.Linq;
using NUnit.Framework;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class FogScreenTests
    {
        private const string Unknown = "Région inconnue";

        private readonly GameData _data = new GameDataReader(ProjectFiles.DataFolder).Read("tutoriel");

        [Test]
        public void R11_7_A_region_keeps_its_name_secret_until_its_fog_is_revealed()
        {
            IGameScreen screen = new GameLauncher(_data, new MemorySaveStore(), () => 1).NewGame();
            ScreenPlayer player = new ScreenPlayer(screen);
            player.ReadEverything();

            Assert.That(screen.View.Regions.Where(region => region.Name == Unknown).Select(region => region.Id), Is.EquivalentTo(screen.View.Regions.Where(region => region.HasFog).Select(region => region.Id)));
            player.Play(new MoveHero("joueur-1", "lame", "allee"));

            Assert.That(screen.View.Regions.Single(region => region.Id == "allee").Name, Is.EqualTo("Allée des Lanternes"));
            Assert.That(screen.View.Journal, Has.Some.EqualTo("La Lame arrive : Allée des Lanternes."));
        }

        [Test]
        public void R11_7_The_road_of_a_creature_does_not_betray_a_hidden_name()
        {
            GameState state = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(1)).Snapshot();
            state.Creatures.Add(new CreatureState { Key = "rampant-foret", DefinitionId = "rampant", RegionId = "verger", Willpower = 8 });

            IGameScreen screen = new GameLauncher(_data, new MemorySaveStore { State = state }, () => 1).Resume();

            Assert.That(screen.View.Regions.Single(region => region.Id == "verger").Details, Does.Contain("avance vers : " + Unknown));
        }
    }
}
