using System.Linq;
using NUnit.Framework;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class EffectScreenTests
    {
        private readonly GameData _data = new GameDataReader(ProjectFiles.DataFolder).Read("chronique-1");

        [Test]
        public void An_effect_waits_for_the_map_to_be_visible_and_is_played_once()
        {
            GameState state = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(1)).Snapshot();
            HeroState hero = state.Heroes[0];
            hero.RegionId = _data.Definition.Regions.Single(region => region.Id == "tunnel").Neighbors[0];
            IGameScreen screen = new GameLauncher(_data, new MemorySaveStore { State = state }, () => 1).Resume();
            screen.SelectHero(hero.Id);

            screen.SelectRegion("tunnel");
            Assert.That(screen.View.Story, Is.Not.Null);
            Assert.That(screen.View.Effects, Is.Empty);

            screen.Press(CommandIds.CloseStory);
            Assert.That(screen.View.Effects, Is.EqualTo(new[] { new EffectView("brume", "tunnel"), new EffectView("apparition", "tunnel") }));

            screen.SelectHero(state.Heroes[1].Id);
            Assert.That(screen.View.Effects, Is.Empty);
        }
    }
}
