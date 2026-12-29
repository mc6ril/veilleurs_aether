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

        [Test]
        public void R11_8_A_creature_under_the_fog_is_only_known_to_be_somewhere()
        {
            GameState state = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(1)).Snapshot();
            state.TriggeredEvents.Add("lanternes");
            state.Fogs.Remove("allee");
            state.Heroes[0].RegionId = "verger";
            IGameScreen screen = new GameLauncher(_data, new MemorySaveStore { State = state }, () => 1).Resume();
            ScreenPlayer player = new ScreenPlayer(screen);

            player.Play(new MoveHero("joueur-1", state.Heroes[0].Id, "jardins"));
            player.ReadEverything();

            Assert.That(screen.View.Regions.SelectMany(region => region.Creatures), Is.Empty);
            Assert.That(screen.View.Regions.Single(region => region.Id == "foret").Details, Does.Not.Contain("Rampant"));
            Assert.That(screen.View.Effects, Is.Empty);
            Assert.That(screen.View.Journal, Has.Some.EqualTo("Le Rampant apparaît quelque part dans la brume."));
            Assert.That(screen.View.Regions.Where(region => region.IsObjective).Select(region => region.Id), Is.EquivalentTo(new[] { "lisiere", "foret", "corniche" }));

            player.Play(new MoveHero("joueur-1", state.Heroes[0].Id, "foret"));
            player.ReadEverything();

            Assert.That(screen.View.Regions.Single(region => region.Id == "foret").Creatures, Has.Count.EqualTo(1));
            Assert.That(screen.View.Regions.Where(region => region.IsObjective).Select(region => region.Id), Is.EqualTo(new[] { "foret" }));
        }

        [Test]
        public void R11_8_The_beast_is_found_at_once_when_its_lair_was_already_revealed()
        {
            GameState state = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(1)).Snapshot();
            state.TriggeredEvents.AddRange(new[] { "lanternes", "foret-decouverte" });
            state.Fogs.RemoveAll(id => id == "allee" || id == "foret");
            state.Heroes[0].RegionId = "verger";
            Game game = Game.Restore(_data.Definition, state, new SeededDice(1));

            game.Execute(new MoveHero("joueur-1", state.Heroes[0].Id, "jardins"));

            Assert.That(game.Snapshot().ObjectiveId, Is.EqualTo("rampant-debusque"));
        }

        [Test]
        public void R11_8_A_hidden_creature_shows_neither_itself_nor_its_road_until_it_leaves_the_fog()
        {
            GameState state = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(1)).Snapshot();
            state.Creatures.Add(new CreatureState { Key = "rampant-terres", DefinitionId = "rampant", RegionId = "terres", Willpower = 8 });
            IGameScreen screen = new GameLauncher(_data, new MemorySaveStore { State = state }, () => 1).Resume();
            ScreenPlayer player = new ScreenPlayer(screen);
            Assert.That(screen.View.Marches, Is.Empty);

            foreach (HeroState hero in state.Heroes)
            {
                player.Play(new EndDay("joueur-1", hero.Id));
            }

            Assert.That(screen.View.Journal, Has.Some.EqualTo("Le Rampant sort de la brume : Viaduc Rouillé."));
            Assert.That(screen.View.Regions.Single(region => region.Id == "viaduc").Creatures, Has.Count.EqualTo(1));
            Assert.That(screen.View.Marches, Has.Count.EqualTo(1));
            Assert.That(screen.View.Effects, Is.EqualTo(new[] { new EffectView("apparition", "viaduc") }));
        }

        [Test]
        public void R11_8_A_creature_that_enters_the_fog_is_lost_from_sight()
        {
            GameState state = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(1)).Snapshot();
            state.Fogs.Remove("marais");
            state.Creatures.Add(new CreatureState { Key = "rampant-marais", DefinitionId = "rampant", RegionId = "marais", Willpower = 8 });
            IGameScreen screen = new GameLauncher(_data, new MemorySaveStore { State = state }, () => 1).Resume();
            ScreenPlayer player = new ScreenPlayer(screen);

            foreach (HeroState hero in state.Heroes)
            {
                player.Play(new EndDay("joueur-1", hero.Id));
            }

            Assert.That(screen.View.Journal, Has.Some.EqualTo("Le Rampant disparaît dans la brume."));
            Assert.That(screen.View.Regions.SelectMany(region => region.Creatures), Is.Empty);
        }
    }
}
