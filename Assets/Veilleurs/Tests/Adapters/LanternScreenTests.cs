using System.Linq;
using NUnit.Framework;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class LanternScreenTests
    {
        [Test]
        public void R4_8_Lanterns_stay_lit_where_any_hero_went_through()
        {
            GameData data = new GameDataReader(ProjectFiles.DataFolder).Read("tutoriel");
            IGameScreen screen = new GameLauncher(data, new MemorySaveStore(), () => 1).NewGame();
            ScreenPlayer player = new ScreenPlayer(screen);
            player.ReadEverything();
            Assert.That(screen.View.Regions.Where(region => region.IsVisited), Is.Empty);

            player.Play(new MoveHero("joueur-1", "lame", "clairiere"));
            player.Play(new MoveHero("joueur-1", "archere", "chaussee"));
            player.Play(new MoveHero("joueur-1", "archere", "citadelle"));

            Assert.That(screen.View.Regions.Where(region => region.IsVisited && !region.IsPlace).Select(region => region.Id), Is.EquivalentTo(new[] { "sentier", "clairiere", "chaussee" }));
        }
    }
}
