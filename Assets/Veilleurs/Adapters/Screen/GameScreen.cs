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
        private readonly EffectPicker _effectPicker;
        private readonly List<EffectView> _effects = new List<EffectView>();
        private readonly List<string> _journal = new List<string>();
        private List<Command> _commands = new List<Command>();
        private GameState _state;
        private string _selectedHeroId;
        private string _pendingRegionId;
        private string _notice = string.Empty;

        public GameScreen(GameData data, IGameTransport transport, bool isNewGame)
        {
            _data = data;
            _transport = transport;
            _names = new GameNames(data);
            _narrator = new FactNarrator(_names);
            _prompt = new ChoicePrompt(data.Definition.Chronicle.UsesGold);
            _fight = new FightReport(data.Definition, _names);
            _map = new MapPresenter(data, _names);
            _effectPicker = new EffectPicker(data.Definition.Chronicle.CitadelId, _names);
            _commandList = new CommandList(data.Definition, _names, _draft, transport.Send, Refresh);
            if (isNewGame)
            {
                _stories.Enqueue(_names.Introduction());
            }

            transport.Received += Receive;
            transport.Connect();
        }

        public event Action Changed;

        public GameView View { get; private set; }

        public void SelectHero(string heroId)
        {
            _selectedHeroId = heroId;
            _pendingRegionId = null;
            Refresh();
        }

        public void SelectRegion(string regionId)
        {
            HeroState hero = Mover();
            MoveView move = View.Regions.Single(region => region.Id == regionId).Move;
            if (hero == null || move == null)
            {
                return;
            }

            if (!move.NeedsConfirmation)
            {
                _transport.Send(new MoveHero(_state.Players.Single(player => player.HeroIds.Contains(hero.Id)).Id, hero.Id, regionId));
                return;
            }

            _pendingRegionId = regionId;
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
            _names.HideRegions(_state.Fogs);
            _pendingRegionId = null;
            _notice = NoticeOf(update);
            _fight.Follow(update);
            foreach (Fact fact in update.Facts)
            {
                Record(fact);
            }

            if (update.Facts.Any(fact => fact is RewardShared) && !update.Facts.Any(fact => fact is CreatureDefeated))
            {
                _fight.Close();
            }

            _draft.Reset();
            SelectFreeHero();
            Refresh();
        }

        private static string NoticeOf(GameUpdate update)
        {
            if (update.Refusal != Refusal.None)
            {
                return "Ce n'est pas possible pour l'instant.";
            }

            return update.IsSaved ? string.Empty : "Attention, la partie n'a pas pu être enregistrée.";
        }

        private void Record(Fact fact)
        {
            string line = _narrator.Tell(fact);
            if (line != null)
            {
                _journal.Add(line);
                _journal.RemoveRange(0, Math.Max(0, _journal.Count - JournalLength));
            }

            if (_effectPicker.Of(fact) is EffectView effect)
            {
                _effects.Add(effect);
            }

            if (fact is EventTriggered triggered && _names.Event(triggered.EventId) is StoryView story)
            {
                _stories.Enqueue(story);
            }

            if (fact is MoveUndone undone)
            {
                _selectedHeroId = undone.HeroId;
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
            HashSet<string> commandIds = new HashSet<string>(_commands.Select(command => command.Id));
            View = new GameView(
                _data.Definition.Chronicle.Id,
                _data.Texts.Title,
                _state.Day,
                _state.Rust,
                _data.Definition.Chronicle.RustLimit,
                _data.Definition.Chronicle.Events.Select(item => item.Trigger).OfType<RustReachedTrigger>().Select(trigger => trigger.Rust).Where(rust => rust > _state.Rust).ToList(),
                _data.Definition.Chronicle.UsesGold,
                HeroCycles.PerDay,
                HeroCycles.OvertimePerDay,
                HeroCycles.OvertimeWillpowerCost,
                HeroDiceCount.FullDiceWillpower,
                _names.Objective(_state.ObjectiveId),
                _notice,
                _prompt.For(_state, _draft.Given),
                End(),
                _state.Status == GameStatus.Won ? _data.Texts.VictoryTitle : "Défaite",
                EndText(),
                _fight.IsShown && _fight.IsOver ? null : _stories.FirstOrDefault(),
                _fight.View(_state),
                _map.Regions(_state, Mover(), _pendingRegionId, commandIds),
                _map.Links,
                _map.Marches(_state),
                TakeEffects(),
                _state.Heroes.Select(ToView).ToList(),
                _commands.Select(command => new CommandView(command.Id, command.Label, command.IsEnabled)).ToList(),
                _journal.ToList());
            Changed?.Invoke();
        }

        private IReadOnlyList<EffectView> TakeEffects()
        {
            if (_fight.IsShown || _stories.Count > 0)
            {
                return Array.Empty<EffectView>();
            }

            List<EffectView> effects = _effects.ToList();
            _effects.Clear();
            return effects;
        }

        private HeroState Mover()
        {
            bool isBusy = _stories.Count > 0 || _fight.IsShown || _state.Fight != null || _state.Reward != null || _state.Status != GameStatus.InProgress;
            return isBusy ? null : _state.Heroes.Find(hero => hero.Id == _selectedHeroId && !hero.DayEnded);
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

            if (_stories.Count > 0 && _state.Fight == null && _state.Reward == null)
            {
                return new[] { new Command(CommandIds.CloseStory, "Continuer", CloseStory) };
            }

            IEnumerable<Command> commands = _commandList.For(_state, _selectedHeroId, _pendingRegionId);
            return _pendingRegionId == null ? commands : commands.Append(new Command(CommandIds.CancelMove, "Annuler", CancelMove));
        }

        private void CloseFight()
        {
            _fight.Close();
            Refresh();
        }

        private void CancelMove()
        {
            _pendingRegionId = null;
            Refresh();
        }

        private void CloseStory()
        {
            _stories.Dequeue();
            Refresh();
        }

        private GameEnd End()
        {
            if (_fight.IsShown || _stories.Count > 0)
            {
                return GameEnd.None;
            }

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
            if (_state.Status == GameStatus.Won)
            {
                return _data.Texts.Victory;
            }

            return _state.Rust >= _data.Definition.Chronicle.RustLimit ? _data.Texts.Defeat : _data.Texts.CitadelLost;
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
                hero.Gold,
                HeroDiceCount.Of(_data.Definition.Heroes.Single(definition => definition.Id == hero.Id), hero.Willpower),
                hero.Cycles,
                hero.OvertimeUsed,
                hero.DayEnded,
                hero.Id == _selectedHeroId,
                hero.Items.Select(itemId => new ItemView(itemId, _names.Item(itemId))).ToList());
        }
    }
}
