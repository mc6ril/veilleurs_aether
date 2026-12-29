using System.Linq;
using NUnit.Framework;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class GameScreenTests
    {
        private readonly GameData _data = new GameDataReader(ProjectFiles.DataFolder).Read("tutoriel");
        private MemorySaveStore _store;
        private IGameScreen _screen;
        private ScreenPlayer _player;

        [SetUp]
        public void StartGame()
        {
            _store = new MemorySaveStore();
            _screen = new GameLauncher(_data, _store, () => 2026).NewGame();
            _player = new ScreenPlayer(_screen);
        }

        [Test]
        public void The_introduction_comes_first()
        {
            Assert.That(_screen.View.Story, Is.Not.Null);
            Assert.That(_screen.View.Commands.Select(command => command.Id), Is.EqualTo(new[] { CommandIds.CloseStory }));

            _screen.Press(CommandIds.CloseStory);

            Assert.That(_screen.View.Story, Is.Null);
        }

        [Test]
        public void Choosing_a_region_moves_the_hero_at_once()
        {
            _player.ReadEverything();

            _screen.SelectHero("archere");
            _screen.SelectRegion("allee");

            Assert.That(HeroShown("archere").RegionId, Is.EqualTo("allee"));
            Assert.That(HeroShown("archere").Cycles, Is.EqualTo(5));
            Assert.That(_store.State, Is.Not.Null);
        }

        [Test]
        public void R4_3_A_move_that_does_not_arrive_must_be_confirmed()
        {
            _player.ReadEverything();
            _screen.SelectHero("lame");
            _screen.SelectRegion("allee");
            _player.ReadEverything();
            _screen.SelectHero("lame");

            _screen.SelectRegion("ravin");
            _player.Press(CommandIds.CancelMove);
            Assert.That(HeroShown("lame").RegionId, Is.EqualTo("allee"));
            Assert.That(CommandIdsShown(), Does.Not.Contain(CommandIds.Move));

            _screen.SelectRegion("ravin");
            _player.Press(CommandIds.Move);
            Assert.That(HeroShown("lame").RegionId, Is.EqualTo("plateaux"));
        }

        [Test]
        public void R4_7_A_move_can_be_undone()
        {
            _player.ReadEverything();
            _screen.SelectHero("lame");
            _screen.SelectRegion("clairiere");
            _screen.SelectHero("archere");

            _player.Press(CommandIds.UndoMove);

            Assert.That(HeroShown("lame").RegionId, Is.EqualTo("citadelle"));
            Assert.That(HeroShown("lame").Cycles, Is.EqualTo(6));
            Assert.That(HeroShown("lame").IsSelected, Is.True);
            Assert.That(CommandIdsShown(), Does.Not.Contain(CommandIds.UndoMove));
        }

        [Test]
        public void R3_3_A_move_that_costs_willpower_must_be_confirmed()
        {
            GameState state = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(1)).Snapshot();
            state.Heroes.Single(hero => hero.Id == "lame").Cycles = 0;
            IGameScreen screen = new GameLauncher(_data, new MemorySaveStore { State = state }, () => 1).Resume();
            screen.SelectHero("lame");

            screen.SelectRegion("sentier");

            Assert.That(screen.View.Regions.Single(region => region.Id == "sentier").Move.WillpowerCost, Is.EqualTo(2));
            Assert.That(screen.View.Heroes.Single(hero => hero.Id == "lame").Willpower, Is.EqualTo(7));
            screen.Press(CommandIds.Move);
            Assert.That(screen.View.Heroes.Single(hero => hero.Id == "lame").Willpower, Is.EqualTo(5));
        }

        [Test]
        public void A_hero_whose_day_is_over_has_no_command()
        {
            _player.ReadEverything();
            _screen.SelectHero("lame");

            _player.Press(CommandIds.EndDay);
            _screen.SelectHero("lame");

            Assert.That(_screen.View.Commands, Is.Empty);
        }

        [Test]
        public void After_the_end_of_a_day_the_next_free_hero_is_selected()
        {
            _player.ReadEverything();
            _screen.SelectHero("lame");

            _player.Press(CommandIds.EndDay);

            Assert.That(_screen.View.Heroes.Single(hero => hero.IsSelected).DayEnded, Is.False);
        }

        [Test]
        public void The_fog_hides_its_content_but_not_its_place()
        {
            Assert.That(_screen.View.Regions.Where(region => region.HasFog).Select(region => region.Id), Is.EquivalentTo(_data.Definition.Chronicle.Fogs.Select(fog => fog.RegionId)));
        }

        [Test]
        public void The_map_shows_where_the_quest_leads_then_the_way_home()
        {
            Assert.That(ObjectivesShown(), Is.EqualTo(new[] { "allee" }));

            PlayUntil(_ => _store.State?.ObjectiveId == "carte");
            Assert.That(ObjectivesShown(), Is.EqualTo(new[] { "foret" }));

            PlayUntil(_ => _store.State.Heroes.Any(hero => hero.Items.Contains("carte")));
            Assert.That(ObjectivesShown(), Is.EqualTo(new[] { "citadelle" }));
        }

        [Test]
        public void A_fight_won_in_one_round_stays_on_screen_until_the_reward_is_shared()
        {
            _player.ReadEverything();
            PlayUntil(view => view.Fight != null && view.Fight.IsOver);

            Assert.That(_screen.View.Fight.Fighters, Is.Not.Empty);
            Assert.That(_screen.View.Fight.CreatureDice, Is.Not.Empty);
            _player.Press(CommandIds.SpreadWillpower);
            _player.Press(CommandIds.ConfirmShare);

            Assert.That(_screen.View.Fight, Is.Null);
        }

        [Test]
        public void An_equal_share_takes_two_clicks()
        {
            ReachReward();

            _player.Press(CommandIds.SpreadWillpower);
            _player.Press(CommandIds.ConfirmShare);

            Assert.That(_store.State.Reward, Is.Null);
        }

        [Test]
        public void A_share_can_be_redone_and_needs_every_point()
        {
            ReachReward();
            string winner = _store.State.Reward.HeroIds[0];

            _player.Press(CommandIds.SpreadWillpower);
            _player.Press(CommandIds.ResetShare);
            Assert.That(IsEnabled(CommandIds.ConfirmShare), Is.False);
            for (int point = 0; point < _store.State.Reward.Amount; point++)
            {
                _player.Press(CommandIds.GivePoint(winner));
            }

            Assert.That(IsEnabled(CommandIds.ConfirmShare), Is.True);
            Assert.That(IsEnabled(CommandIds.GivePoint(winner)), Is.False);
        }

        [Test]
        public void A_prompt_explains_every_awaited_choice()
        {
            _player.ReadEverything();
            Assert.That(_screen.View.Prompt, Is.Empty);

            PlayUntil(_ => _store.State?.Fight != null);
            Assert.That(_screen.View.Prompt, Is.Not.Empty);

            PlayUntil(_ => _store.State?.Reward != null);
            Assert.That(_screen.View.Prompt, Is.Not.Empty);
        }

        [Test]
        public void The_tutorial_can_be_won_with_the_buttons_alone()
        {
            _player.ReadEverything();

            PlayUntil(view => view.End != GameEnd.None);

            Assert.That(_screen.View.End, Is.EqualTo(GameEnd.Victory));
            Assert.That(_screen.View.Commands, Is.Empty);
        }

        private string[] ObjectivesShown()
        {
            return _screen.View.Regions.Where(region => region.IsObjective).Select(region => region.Id).ToArray();
        }

        private void ReachReward()
        {
            _player.ReadEverything();
            PlayUntil(_ => _store.State?.Reward != null);
        }

        private void PlayUntil(System.Func<GameView, bool> reached)
        {
            GameState start = Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(2026)).PublicSnapshot();
            TutorialBot bot = new TutorialBot(_data.Definition, new BotStyle("prudent", 0, 3, false, 2), 1);
            for (int count = 0; count < 2000 && !reached(_screen.View); count++)
            {
                _player.ReadEverything();
                if (_screen.View.End == GameEnd.None)
                {
                    _player.Play(bot.Next(_store.State ?? start));
                }
            }

            Assert.That(reached(_screen.View), Is.True);
        }

        private string[] CommandIdsShown()
        {
            return _screen.View.Commands.Select(command => command.Id).ToArray();
        }

        private bool IsEnabled(string commandId)
        {
            return _screen.View.Commands.Single(command => command.Id == commandId).IsEnabled;
        }

        private HeroView HeroShown(string heroId)
        {
            return _screen.View.Heroes.Single(hero => hero.Id == heroId);
        }
    }
}
