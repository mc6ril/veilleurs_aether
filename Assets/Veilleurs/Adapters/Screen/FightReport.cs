using System;
using System.Collections.Generic;
using System.Linq;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    internal sealed class FightReport
    {
        private readonly GameDefinition _definition;
        private readonly GameNames _names;
        private readonly Dictionary<string, int> _rolledForces = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _losses = new Dictionary<string, int>();
        private readonly HashSet<string> _fallen = new HashSet<string>();
        private Dictionary<string, int> _forces = new Dictionary<string, int>();
        private List<HeroRollState> _rolls = new List<HeroRollState>();
        private IReadOnlyList<int> _creatureDice = Array.Empty<int>();
        private CreatureDefinition _creature;
        private int _creatureForce;
        private bool _isResolved;
        private bool _isWon;
        private int _creatureLoss;
        private int _willpower;
        private int _round;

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
            RememberForces(state);
            _round = state.Fight.Round;
            foreach (HeroRollState roll in state.Fight.Rolls)
            {
                AddRoll(roll.HeroId, roll.Dice);
            }
        }

        public void Follow(GameUpdate update)
        {
            foreach (Fact fact in update.Facts)
            {
                Follow(fact, update.State);
            }

            RememberForces(update.State);
        }

        public void Close()
        {
            IsShown = false;
        }

        public FightView View(GameState state)
        {
            if (!IsShown)
            {
                return null;
            }

            List<FighterView> fighters = state.Heroes.Where(hero => IsConcerned(state.Fight, hero.Id)).Select(hero => ToView(state.Fight, hero)).ToList();
            return new FightView(
                _creature.Id,
                _names.Creature(_creature.Id),
                _willpower,
                _creature.Willpower,
                _creatureForce,
                _creatureLoss,
                _creatureDice,
                CountedValue(),
                ScoreOfCreature(),
                fighters.Sum(fighter => fighter.Score),
                _round,
                IsOver,
                Status(fighters),
                fighters);
        }

        private void Follow(Fact fact, GameState state)
        {
            switch (fact)
            {
                case FightStarted started:
                    Open(state, started.CreatureKey);
                    break;
                case RoundStarted round:
                    ClearRound();
                    _round = round.Round;
                    break;
                case HeroRolled rolled:
                    AddRoll(rolled.HeroId, rolled.Dice);
                    break;
                case DieFlipped flipped:
                    _rolls.Single(roll => roll.HeroId == flipped.TargetHeroId).Dice[flipped.DieIndex] = flipped.Value;
                    break;
                case CreatureRolled creature:
                    _creatureDice = creature.Dice;
                    break;
                case RoundResolved _:
                    _isResolved = true;
                    break;
                case HeroWillpowerChanged hurt when _isResolved && !IsOver && hurt.Delta < 0:
                    _losses[hurt.HeroId] = -hurt.Delta;
                    break;
                case HeroFell fell:
                    _fallen.Add(fell.HeroId);
                    break;
                case CreatureWillpowerChanged changed when IsShown && !IsOver:
                    _willpower = changed.Willpower;
                    _creatureLoss = Math.Max(0, -changed.Delta);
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
            _creatureForce = opponent == null ? _creature.Force : CreatureForce.Of(_creature, opponent);
            _willpower = opponent?.Willpower ?? _creature.Willpower;
            _round = 0;
            _isWon = false;
            IsOver = false;
            IsShown = true;
            ClearRound();
        }

        private void ClearRound()
        {
            _rolls = new List<HeroRollState>();
            _rolledForces.Clear();
            _losses.Clear();
            _fallen.Clear();
            _creatureDice = Array.Empty<int>();
            _creatureLoss = 0;
            _isResolved = false;
        }

        private void AddRoll(string heroId, IEnumerable<int> dice)
        {
            _rolls.Add(new HeroRollState { HeroId = heroId, Dice = dice.ToList() });
            _rolledForces[heroId] = _forces[heroId];
        }

        private void RememberForces(GameState state)
        {
            _forces = state.Heroes.ToDictionary(hero => hero.Id, hero => hero.Force);
        }

        private bool IsConcerned(FightState fight, string heroId)
        {
            return _rolls.Any(roll => roll.HeroId == heroId)
                || (fight != null && (fight.Participants.Contains(heroId) || fight.Awaited.Contains(heroId)));
        }

        private FighterView ToView(FightState fight, HeroState hero)
        {
            IReadOnlyList<int> dice = _rolls.Find(roll => roll.HeroId == hero.Id)?.Dice ?? new List<int>();
            int force = _rolledForces.TryGetValue(hero.Id, out int rolled) ? rolled : hero.Force;
            HeroDefinition definition = _definition.Heroes.Single(candidate => candidate.Id == hero.Id);
            return new FighterView(
                hero.Id,
                _names.Hero(hero.Id),
                force,
                hero.Willpower,
                _losses.TryGetValue(hero.Id, out int loss) ? loss : 0,
                dice.ToList(),
                dice.Count == 0 ? 0 : HeroScore.Of(definition, force, dice),
                StatusOf(fight, hero.Id));
        }

        private string StatusOf(FightState fight, string heroId)
        {
            if (_fallen.Contains(heroId))
            {
                return "À terre : perd 1 de force et revient à 3 de volonté";
            }

            if (fight == null || fight.Awaited.Contains(heroId))
            {
                return string.Empty;
            }

            if (!fight.Participants.Contains(heroId))
            {
                return "S'est retiré";
            }

            switch (fight.Phase)
            {
                case FightPhase.Gathering:
                    return "Participe";
                case FightPhase.Deciding:
                    return "Reste au combat";
                default:
                    return string.Empty;
            }
        }

        private int CountedValue()
        {
            return _creatureDice.Count == 0 ? 0 : CreatureScore.CountedValue(_creatureDice);
        }

        private int ScoreOfCreature()
        {
            return _creatureDice.Count == 0 ? 0 : CreatureScore.Of(_creatureForce, _creatureDice);
        }

        private string Status(IReadOnlyList<FighterView> fighters)
        {
            if (_isWon)
            {
                return $"Victoire contre {FrenchText.Inside(_names.Creature(_creature.Id))} !";
            }

            if (IsOver)
            {
                return $"Plus personne au combat : {FrenchText.Inside(_names.Creature(_creature.Id))} récupère toute sa volonté.";
            }

            if (!_isResolved)
            {
                return string.Empty;
            }

            int lead = fighters.Sum(fighter => fighter.Score) - ScoreOfCreature();
            if (lead == 0)
            {
                return "Égalité : personne n'est blessé.";
            }

            return lead > 0
                ? $"Round gagné : {FrenchText.Inside(_names.Creature(_creature.Id))} perd {_creatureLoss} de volonté."
                : $"{(_creatureDice.Count(die => die == CountedValue()) > 1 ? "Dés identiques ! " : string.Empty)}Round perdu : les héros encaissent {FrenchText.Count(-lead, "dégât")}.";
        }
    }
}
