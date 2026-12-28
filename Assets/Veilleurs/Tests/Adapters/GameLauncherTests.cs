using System.Linq;
using NUnit.Framework;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class GameLauncherTests
    {
        private readonly GameData _data = new GameDataReader(ProjectFiles.DataFolder).Read("tutoriel");

        [Test]
        public void A_started_game_can_be_resumed()
        {
            MemorySaveStore store = new MemorySaveStore();
            GameLauncher launcher = new GameLauncher(_data, store, () => 1);
            Assert.That(launcher.CanResume, Is.False);
            IGameScreen screen = launcher.NewGame();
            new ScreenPlayer(screen).ReadEverything();
            screen.SelectHero("lame");
            screen.Press(CommandIds.EndDay);

            Assert.That(launcher.CanResume, Is.True);
            IGameScreen resumed = launcher.Resume();

            Assert.That(resumed.View.Heroes.Single(hero => hero.Id == "lame").DayEnded, Is.True);
            Assert.That(resumed.View.Story, Is.Null);
        }

        [TestCase(GameStatus.Won, 0, false)]
        [TestCase(GameStatus.InProgress, 1, false)]
        [TestCase(GameStatus.InProgress, 0, true)]
        public void Only_an_unfinished_game_of_this_version_is_resumed(GameStatus status, int versionGap, bool expected)
        {
            GameState state = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(1)).Snapshot();
            state.Status = status;
            state.ChronicleVersion += versionGap;

            Assert.That(new GameLauncher(_data, new MemorySaveStore { State = state }, () => 1).CanResume, Is.EqualTo(expected));
        }

        [Test]
        public void A_fight_in_progress_is_shown_again_after_resuming()
        {
            Game game = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(1));
            GameState state = game.Snapshot();
            state.Creatures.Add(new CreatureState { Key = "test", DefinitionId = "sentinelle-endommagee", RegionId = "citadelle", Willpower = 16, Immobile = true });
            Game fighting = Game.Restore(_data.Definition, state, new SeededDice(5));
            fighting.Execute(new StartFight("joueur-1", "tisseur", "test"));
            foreach (string hero in new[] { "lame", "archere", "forgeron" })
            {
                fighting.Execute(new DeclineFight("joueur-1", hero));
            }

            IGameScreen resumed = new GameLauncher(_data, new MemorySaveStore { State = fighting.Snapshot() }, () => 1).Resume();

            Assert.That(resumed.View.Fight.Fighters.Single().Dice.Count, Is.EqualTo(1));
            Assert.That(resumed.View.Commands.Select(command => command.Id), Does.Contain(CommandIds.KeepDice));
        }

        [Test]
        public void R2_7_Only_low_dice_are_offered_to_the_Tisseur()
        {
            GameState state = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(1)).Snapshot();
            state.Creatures.Add(new CreatureState { Key = "test", DefinitionId = "rampant", RegionId = "citadelle", Willpower = 10, Immobile = true });
            state.Fight = new FightState
            {
                CreatureKey = "test",
                Phase = FightPhase.Flipping,
                Round = 1,
                Participants = { "lame", "tisseur" },
                Awaited = { "tisseur" },
                Rolls = { new HeroRollState { HeroId = "lame", Dice = { 6, 3, 4 } }, new HeroRollState { HeroId = "tisseur", Dice = { 1 } } }
            };

            IGameScreen screen = new GameLauncher(_data, new MemorySaveStore { State = state }, () => 1).Resume();

            Assert.That(
                screen.View.Commands.Select(command => command.Id),
                Is.EqualTo(new[] { CommandIds.Flip("lame", 1), CommandIds.Flip("tisseur", 0), CommandIds.KeepDice }));
        }

        [Test]
        public void R2_9_A_lost_round_shows_the_score_the_loss_and_the_fall()
        {
            GameState state = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(1)).Snapshot();
            state.Creatures.Add(new CreatureState { Key = "test", DefinitionId = "colosse", RegionId = "citadelle", Willpower = 30, Immobile = true });
            state.Heroes.ForEach(hero => hero.DayEnded = hero.Id != "archere");
            IGameScreen screen = new GameLauncher(_data, new MemorySaveStore { State = state }, () => 1).Resume();

            screen.Press(CommandIds.Attack("test"));

            FightView fight = screen.View.Fight;
            FighterView archere = fight.Fighters.Single();
            Assert.That(archere.Force, Is.EqualTo(2));
            Assert.That(archere.Score, Is.EqualTo(archere.Dice.Max() + 2));
            Assert.That(fight.HeroScore, Is.EqualTo(archere.Score));
            Assert.That(fight.CreatureScore, Is.EqualTo(CreatureScore.Of(_data.Definition.Creatures.Single(creature => creature.Id == "colosse").Force, fight.CreatureDice)));
            Assert.That((archere.Loss, archere.Willpower), Is.EqualTo((7, 3)));
            Assert.That(fight.CreatureLoss, Is.EqualTo(0));
        }

        [Test]
        public void Every_hero_in_range_is_shown_before_answering()
        {
            GameState state = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(1)).Snapshot();
            state.Creatures.Add(new CreatureState { Key = "test", DefinitionId = "rampant", RegionId = "citadelle", Willpower = 10, Immobile = true });
            IGameScreen screen = new GameLauncher(_data, new MemorySaveStore { State = state }, () => 1).Resume();
            screen.SelectHero("lame");
            screen.Press(CommandIds.Attack("test"));

            screen.Press(CommandIds.Decline("forgeron"));

            Assert.That(screen.View.Fight.Fighters.Select(fighter => fighter.HeroId), Is.EquivalentTo(new[] { "lame", "archere", "tisseur" }));
        }

        [Test]
        public void R5_2_and_R5_11_All_awaited_heroes_can_answer_at_once()
        {
            GameState state = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(1)).Snapshot();
            state.Creatures.Add(new CreatureState { Key = "test", DefinitionId = "sentinelle-rouillee", RegionId = "citadelle", Willpower = 30, Immobile = true });
            state.Heroes.ForEach(hero => (hero.Willpower, hero.DayEnded) = (20, hero.Id == "tisseur"));
            IGameScreen screen = new GameLauncher(_data, new MemorySaveStore { State = state }, () => 1).Resume();
            screen.SelectHero("lame");
            screen.Press(CommandIds.Attack("test"));

            screen.Press(CommandIds.JoinAll);
            Assert.That(screen.View.Fight.Fighters.Count(fighter => fighter.Dice.Count > 0), Is.EqualTo(3));
            Assert.That(screen.View.Fight.Round, Is.EqualTo(1));

            screen.Press(CommandIds.ContinueAll);
            Assert.That(screen.View.Fight.Round, Is.EqualTo(2));
        }

        [Test]
        public void A_creature_beaten_by_the_very_first_action_is_still_shown()
        {
            GameState state = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(1)).Snapshot();
            state.Creatures.Add(new CreatureState { Key = "rampant-foret", DefinitionId = "rampant", RegionId = "citadelle", Willpower = 1, Immobile = true });
            state.Heroes.ForEach(hero => hero.DayEnded = hero.Id != "lame");
            state.Heroes.Single(hero => hero.Id == "lame").Force = 20;
            IGameScreen screen = new GameLauncher(_data, new MemorySaveStore { State = state }, () => 1).Resume();

            screen.Press(CommandIds.Attack("rampant-foret"));

            Assert.That(screen.View.Fight.IsOver, Is.True);
            Assert.That(screen.View.Fight.CreatureMaximumWillpower, Is.EqualTo(8));
            Assert.That(screen.View.Fight.CreatureWillpower, Is.EqualTo(0));
        }

        [Test]
        public void A_creature_on_the_map_is_identified_by_its_kind()
        {
            GameState state = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(1)).Snapshot();
            state.Creatures.Add(new CreatureState { Key = "rampant-foret", DefinitionId = "rampant", RegionId = "citadelle", Willpower = 10, Immobile = true });

            IGameScreen screen = new GameLauncher(_data, new MemorySaveStore { State = state }, () => 1).Resume();

            RegionView citadel = screen.View.Regions.Single(region => region.Id == "citadelle");
            Assert.That(citadel.Creatures.Select(creature => creature.Id), Is.EqualTo(new[] { "rampant" }));
        }

        [Test]
        public void A_game_stopped_at_the_share_can_go_on()
        {
            GameState state = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(1)).Snapshot();
            state.Reward = new RewardState { Amount = 3, HeroIds = { "tisseur", "archere" } };
            IGameScreen screen = new GameLauncher(_data, new MemorySaveStore { State = state }, () => 1).Resume();
            Assert.That(screen.View.Prompt, Is.Not.Empty);

            screen.Press(CommandIds.SpreadWillpower);
            screen.Press(CommandIds.ConfirmShare);
            screen.SelectHero("forgeron");
            screen.SelectRegion("allee");

            Assert.That(screen.View.Prompt, Is.Empty);
            Assert.That(screen.View.Heroes.Single(hero => hero.Id == "forgeron").RegionId, Is.EqualTo("allee"));
        }
    }
}
