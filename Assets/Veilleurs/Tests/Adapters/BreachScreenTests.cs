using System.Linq;
using NUnit.Framework;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class BreachScreenTests
    {
        private readonly GameData _data = WithBreach(new GameDataReader(ProjectFiles.DataFolder).Read("tutoriel"));

        [Test]
        public void R14_1_The_rumbling_breach_is_shown_and_its_creature_is_named()
        {
            GameLauncher launcher = new GameLauncher(_data, new MemorySaveStore(), () => 1);
            IGameScreen screen = launcher.NewGame();
            ScreenPlayer player = new ScreenPlayer(screen);
            player.ReadEverything();
            Assert.That(Sentier(screen).Sites.Single().Kind, Is.EqualTo("breche-gronde"));

            foreach (string hero in screen.View.Heroes.Select(hero => hero.Id).ToList())
            {
                player.Play(new EndDay("joueur-1", hero));
            }

            Assert.That(Sentier(screen).Creatures.Single().Id, Is.EqualTo("rampant"));
            Assert.That(launcher.Resume().View.Regions.Single(region => region.Id == "sentier").Creatures.Single().Id, Is.EqualTo("rampant"));
        }

        [Test]
        public void R14_4_A_hero_on_the_spot_can_close_the_breach()
        {
            IGameScreen screen = new GameLauncher(_data, new MemorySaveStore(), () => 1).NewGame();
            ScreenPlayer player = new ScreenPlayer(screen);
            player.ReadEverything();
            player.Play(new MoveHero("joueur-1", "lame", "sentier"));
            player.ReadEverything();
            screen.SelectHero("lame");

            player.Press(CommandIds.CloseBreach);

            Assert.That(Sentier(screen).Sites, Is.Empty);
        }

        private static RegionView Sentier(IGameScreen screen)
        {
            return screen.View.Regions.Single(region => region.Id == "sentier");
        }

        private static GameData WithBreach(GameData data)
        {
            ChronicleDefinition chronicle = data.Definition.Chronicle with { Breaches = new[] { new BreachDefinition("sentier", "rampant", 3) } };
            return data with { Definition = data.Definition with { Chronicle = chronicle } };
        }
    }
}
