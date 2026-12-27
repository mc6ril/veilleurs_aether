using System;
using System.Collections.Generic;
using System.Linq;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    public sealed class GameScreen : IGameScreen
    {
        private const int JournalLength = 200;

        private readonly GameData _data;
        private readonly IGameTransport _transport;
        private readonly GameNames _names;
        private readonly FactNarrator _narrator;
        private readonly ChoicePrompt _prompt;
        private readonly FightReport _fight;
        private readonly MapPresenter _map;
        private readonly RewardDraft _draft = new RewardDraft();
        private readonly CommandList _commandList;
        private readonly Queue<StoryView> _stories = new Queue<StoryView>();
        private readonly List<string> _journal = new List<string>();
        private List<Command> _commands = new List<Command>();
        private GameState _state;
        private string _selectedHeroId;
        private string _selectedRegionId;
        private string _notice = string.Empty;

        public GameScreen(GameData data, IGameTransport transport, bool isNewGame)
        {
            _data = data;
            _transport = transport;
            _names = new GameNames(data);
            _narrator = new FactNarrator(_names);
            _prompt = new ChoicePrompt(_names);
            _fight = new FightReport(data.Definition, _names);
            _map = new MapPresenter(data, _names);
            _commandList = new CommandList(data.Definition, _names, _draft, transport.Send, Refresh);
            if (isNewGame)
            {
                _stories.Enqueue(new StoryView(data.Texts.Title, data.Texts.Introduction));
            }

            transport.Received += Receive;
            transport.Connect();
        }

        public event Action Changed;

        public GameView View { get; private set; }

        public void SelectHero(string heroId)
        {
            _selectedHeroId = heroId;
            Refresh();
        }

        public void SelectRegion(string regionId)
        {
            _selectedRegionId = regionId;
            Refresh();
        }

        public void Press(string commandId)
        {
            _commands.Find(command => command.Id == commandId && command.IsEnabled)?.Run();
        }

        private void Receive(GameUpdate update)
        {
            if (_state == null)
            {
                _fight.Restore(update.State);
            }

            _state = update.State;
            _notice = NoticeOf(update);
            _fight.Follow(update);
            foreach (Fact fact in update.Facts)
            {
                Record(fact);
            }

            if (_state.Reward != null)
            {
                _draft.ProposeEqualShare(_state.Reward);
            }

            SelectFreeHero();
            Refresh();
        }

        private static string NoticeOf(GameUpdate update)
        {
            if (update.Refusal != Refusal.None)
            {
                return "Action impossible.";
            }

            return update.IsSaved ? string.Empty : "La partie n'a pas pu être enregistrée.";
        }

        private void Record(Fact fact)
        {
            string line = _narrator.Tell(fact);
            if (line != null)
            {
                _journal.Add(line);
                _journal.RemoveRange(0, Math.Max(0, _journal.Count - JournalLength));
            }

            if (fact is EventTriggered triggered)
            {
                _stories.Enqueue(_names.Event(triggered.EventId));
            }

            if (fact is HeroMoved)
            {
                _selectedRegionId = null;
            }
        }

        private void SelectFreeHero()
        {
            HeroState selected = _state.Heroes.Find(hero => hero.Id == _selectedHeroId);
            if (selected == null || selected.DayEnded)
            {
                _selectedHeroId = (_state.Heroes.Find(hero => !hero.DayEnded) ?? _state.Heroes[0]).Id;
            }
        }

        private void Refresh()
        {
            _commands = AvailableCommands().ToList();
            View = new GameView(
                _data.Texts.Title,
                _state.Day,
                _state.Rust,
                _data.Definition.Chronicle.RustLimit,
                _names.Objective(_state.ObjectiveId),
                _map.Details(_state, _selectedRegionId),
                _notice,
                _prompt.For(_state),
                End(),
                EndText(),
                _fight.IsShown && _fight.IsOver ? null : _stories.FirstOrDefault(),
                _fight.View(),
                _map.Regions(_state, _selectedRegionId),
                _map.Links,
                _state.Heroes.Select(ToView).ToList(),
                _commands.Select(command => new CommandView(command.Id, command.Label, command.IsEnabled)).ToList(),
                _journal.ToList());
            Changed?.Invoke();
        }

        private IEnumerable<Command> AvailableCommands()
        {
            if (End() != GameEnd.None)
            {
                return Array.Empty<Command>();
            }

            if (_fight.IsShown && _fight.IsOver && _state.Reward == null)
            {
                return new[] { new Command(CommandIds.CloseFight, "Quitter le combat", CloseFight) };
            }

            return _stories.Count > 0 && _state.Fight == null && _state.Reward == null
                ? new[] { new Command(CommandIds.CloseStory, "Continuer", CloseStory) }
                : _commandList.For(_state, _selectedHeroId, _selectedRegionId);
        }

        private void CloseFight()
        {
            _fight.Close();
            Refresh();
        }

        private void CloseStory()
        {
            _stories.Dequeue();
            Refresh();
        }

        private GameEnd End()
        {
            switch (_state.Status)
            {
                case GameStatus.Won:
                    return GameEnd.Victory;
                case GameStatus.Lost:
                    return GameEnd.Defeat;
                default:
                    return GameEnd.None;
            }
        }

        private string EndText()
        {
            return End() == GameEnd.Victory ? _data.Texts.Victory : _data.Texts.Defeat;
        }

        private HeroView ToView(HeroState hero)
        {
            return new HeroView(
                hero.Id,
                _names.Hero(hero.Id),
                _names.HeroAbility(hero.Id),
                hero.RegionId,
                _names.Region(hero.RegionId),
                hero.Willpower,
                hero.Force,
                hero.Cycles,
                hero.OvertimeUsed,
                hero.DayEnded,
                hero.Id == _selectedHeroId,
                hero.Items.Select(_names.Item).ToList());
        }
    }
}
