using System.Collections.Generic;
using System.Linq;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    internal sealed class FightReport
    {
        private readonly GameDefinition _definition;
        private readonly GameNames _names;
        private List<HeroRollState> _rolls = new List<HeroRollState>();
        private Dictionary<string, int> _forces = new Dictionary<string, int>();
        private IReadOnlyList<int> _creatureDice = new List<int>();
        private RoundResolved _result;
        private CreatureDefinition _creature;
        private int _willpower;
        private int _round;
        private bool _isWon;

        public FightReport(GameDefinition definition, GameNames names)
        {
            _definition = definition;
            _names = names;
        }

        public bool IsShown { get; private set; }

        public bool IsOver { get; private set; }

        public void Restore(GameState state)
        {
            if (state.Fight == null)
            {
                return;
            }

            Open(state, state.Fight.CreatureKey);
            _round = state.Fight.Round;
            _rolls = state.Fight.Rolls;
            RememberForces(state);
        }

        public void Follow(GameUpdate update)
        {
            foreach (Fact fact in update.Facts)
            {
                Follow(fact, update.State);
            }

            if (IsShown && !IsOver)
            {
                RememberForces(update.State);
            }
        }

        public void Close()
        {
            IsShown = false;
        }

        public FightView View()
        {
            return IsShown
                ? new FightView(
                    _names.Creature(_creature.Id),
                    _willpower,
                    _creature.Willpower,
                    _creature.Force,
                    _round,
                    IsOver,
                    Status(),
                    _rolls.Select(roll => new DiceRollView(roll.HeroId, _names.Hero(roll.HeroId), _forces[roll.HeroId], roll.Dice)).ToList(),
                    _creatureDice)
                : null;
        }

        private void Follow(Fact fact, GameState state)
        {
            switch (fact)
            {
                case FightStarted started:
                    RememberForces(state);
                    Open(state, started.CreatureKey);
                    break;
                case RoundStarted round:
                    _round = round.Round;
                    _rolls = new List<HeroRollState>();
                    _creatureDice = new List<int>();
                    _result = null;
                    break;
                case HeroRolled rolled:
                    _rolls.Add(new HeroRollState { HeroId = rolled.HeroId, Dice = rolled.Dice.ToList() });
                    break;
                case DieFlipped flipped:
                    _rolls.Single(roll => roll.HeroId == flipped.TargetHeroId).Dice[flipped.DieIndex] = flipped.Value;
                    break;
                case CreatureRolled creature:
                    _creatureDice = creature.Dice;
                    break;
                case RoundResolved resolved:
                    _result = resolved;
                    break;
                case CreatureWillpowerChanged willpower when IsShown && !IsOver:
                    _willpower = willpower.Willpower;
                    break;
                case CreatureDefeated _:
                    IsOver = true;
                    _isWon = true;
                    break;
                case FightEnded _:
                    IsOver = true;
                    break;
            }
        }

        private void Open(GameState state, string creatureKey)
        {
            CreatureState opponent = state.Creatures.Find(creature => creature.Key == creatureKey);
            string id = opponent?.DefinitionId ?? _names.CreatureId(creatureKey);
            _creature = _definition.Creatures.Single(creature => creature.Id == id);
            _willpower = opponent?.Willpower ?? _creature.Willpower;
            _round = 0;
            _rolls = new List<HeroRollState>();
            _creatureDice = new List<int>();
            _result = null;
            _isWon = false;
            IsOver = false;
            IsShown = true;
        }

        private void RememberForces(GameState state)
        {
            _forces = state.Heroes.ToDictionary(hero => hero.Id, hero => hero.Force);
        }

        private string Status()
        {
            string score = _result == null ? string.Empty : $"Héros {_result.HeroScore} contre {_result.CreatureScore}. ";
            if (_isWon)
            {
                return score + "Victoire !";
            }

            if (IsOver)
            {
                return score + "Plus aucun héros ne combat.";
            }

            return _round == 0 ? "Qui participe ?" : score;
        }
    }
}
