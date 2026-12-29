using System;
using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    internal sealed class Fighting
    {
        private const int RoundCost = 1;

        private readonly GameContext _context;
        private readonly RegionGraph _graph;
        private readonly HeroCondition _condition;
        private readonly FightDamage _damage;
        private readonly RewardSharing _rewards;
        private readonly Story _story;
        private readonly RustClock _rust;
        private readonly HeroDice _dice;

        public Fighting(
            GameContext context,
            RegionGraph graph,
            HeroCondition condition,
            FightDamage damage,
            RewardSharing rewards,
            Story story,
            RustClock rust)
        {
            _context = context;
            _graph = graph;
            _condition = condition;
            _damage = damage;
            _rewards = rewards;
            _story = story;
            _rust = rust;
            _dice = new HeroDice(context, condition);
        }

        private FightState Fight => _context.State.Fight;

        private IEnumerable<HeroState> Participants => Fight.Participants.Select(_context.Hero);

        public Refusal Start(HeroState hero, string creatureKey)
        {
            CreatureState creature = _context.FindCreature(creatureKey);
            if (creature == null || !CreatureSight.IsSeen(_context.State, creature))
            {
                return Refusal.UnknownCreature;
            }

            if (!IsInRange(hero, creature))
            {
                return Refusal.CreatureOutOfRange;
            }

            if (!_condition.CanPay(hero, RoundCost))
            {
                return Refusal.NotEnoughCycles;
            }

            _context.State.Fight = new FightState { CreatureKey = creatureKey, Participants = { hero.Id } };
            _context.Emit(new FightStarted(hero.Id, creatureKey));
            Await(FightPhase.Gathering, _context.State.Heroes.Where(other => other != hero && CanJoin(other, creature)));
            StartRoundWhenReady();
            return Refusal.None;
        }

        public Refusal Answer(FightAnswer answer)
        {
            if (Fight == null || !Fight.Awaited.Contains(answer.HeroId) || PhaseOf(answer) != Fight.Phase)
            {
                return Refusal.NotAwaited;
            }

            Refusal refusal = answer is FlipDie flip ? Flip(flip) : Refusal.None;
            if (refusal != Refusal.None)
            {
                return refusal;
            }

            Fight.Awaited.Remove(answer.HeroId);
            switch (answer)
            {
                case JoinFight _:
                    Fight.Participants.Add(answer.HeroId);
                    _context.Emit(new HeroJoinedFight(answer.HeroId));
                    break;
                case DeclineFight _:
                    _context.Emit(new HeroDeclinedFight(answer.HeroId));
                    break;
                case LeaveFight _:
                    Leave(answer.HeroId);
                    break;
            }

            if (Fight.Phase == FightPhase.Flipping)
            {
                Resolve();
            }

            StartRoundWhenReady();
            return Refusal.None;
        }

        private static FightPhase PhaseOf(FightAnswer answer)
        {
            switch (answer)
            {
                case JoinFight _:
                case DeclineFight _:
                    return FightPhase.Gathering;
                case FlipDie _:
                case KeepDice _:
                    return FightPhase.Flipping;
                default:
                    return FightPhase.Deciding;
            }
        }

        private bool IsInRange(HeroState hero, CreatureState creature)
        {
            return hero.RegionId == creature.RegionId
                || (_context.DefinitionOf(hero).Range == HeroRange.Ranged && _graph.AreNeighbors(hero.RegionId, creature.RegionId));
        }

        private bool CanJoin(HeroState hero, CreatureState creature)
        {
            return !hero.DayEnded && IsInRange(hero, creature) && _condition.CanPay(hero, RoundCost);
        }

        private void Await(FightPhase phase, IEnumerable<HeroState> heroes)
        {
            Fight.Phase = phase;
            Fight.Awaited = heroes.Select(hero => hero.Id).ToList();
        }

        private void StartRoundWhenReady()
        {
            while (Fight != null && Fight.Awaited.Count == 0)
            {
                StartRound();
            }
        }

        private void StartRound()
        {
            foreach (HeroState hero in Participants.Where(hero => !_condition.CanPay(hero, RoundCost)).ToList())
            {
                Leave(hero.Id);
            }

            if (Fight.Participants.Count == 0)
            {
                Abandon();
                return;
            }

            Fight.Round++;
            _context.Emit(new RoundStarted(Fight.Round));
            foreach (HeroState hero in Participants)
            {
                _condition.Pay(hero, RoundCost);
            }

            Fight.Rolls = Participants.Select(_dice.Roll).ToList();
            bool canFlip = Fight.Rolls.Any(roll => roll.Dice.Any(DieFlip.IsAllowed));
            Await(FightPhase.Flipping, Participants.Where(hero => canFlip && _context.DefinitionOf(hero).Ability == HeroAbility.FlipDie));
            if (Fight.Awaited.Count == 0)
            {
                Resolve();
            }
        }

        private Refusal Flip(FlipDie flip)
        {
            HeroRollState roll = Fight.Rolls.Find(candidate => candidate.HeroId == flip.TargetHeroId);
            if (roll == null || flip.DieIndex < 0 || flip.DieIndex >= roll.Dice.Count)
            {
                return Refusal.UnknownDie;
            }

            if (!DieFlip.IsAllowed(roll.Dice[flip.DieIndex]))
            {
                return Refusal.DieTooHigh;
            }

            _context.Emit(new DieFlipped(flip.HeroId, flip.TargetHeroId, flip.DieIndex, _dice.Flip(roll, flip.DieIndex)));
            return Refusal.None;
        }

        private void Resolve()
        {
            CreatureState creature = _context.FindCreature(Fight.CreatureKey);
            CreatureDefinition definition = _context.DefinitionOf(creature);
            List<int> dice = Enumerable.Range(0, definition.Dice).Select(_ => _context.Dice.Roll(definition.Sides)).ToList();
            _context.Emit(new CreatureRolled(creature.Key, dice));

            int heroScore = Fight.Rolls.Sum(_dice.Score);
            int creatureScore = CreatureScore.Of(CreatureForce.Of(definition, creature), dice);
            _context.Emit(new RoundResolved(heroScore, creatureScore));

            if (heroScore > creatureScore)
            {
                _damage.HurtCreature(creature, heroScore - creatureScore);
            }
            else if (creatureScore > heroScore)
            {
                _damage.HurtHeroes(Participants, creatureScore - heroScore);
            }

            Conclude(creature, definition);
        }

        private void Conclude(CreatureState creature, CreatureDefinition definition)
        {
            if (creature.Willpower == 0)
            {
                Win(creature, definition);
                return;
            }

            foreach (HeroState hero in Participants.Where(hero => hero.Willpower == 0).ToList())
            {
                Leave(hero.Id);
                _condition.Fall(hero);
            }

            Await(FightPhase.Deciding, Participants.Where(hero => _condition.CanPay(hero, RoundCost)));
        }

        private void Win(CreatureState creature, CreatureDefinition definition)
        {
            List<string> winners = Fight.Participants;
            _context.State.Fight = null;
            _context.State.Creatures.Remove(creature);
            _context.Emit(new CreatureDefeated(creature.Key, creature.DefinitionId, creature.RegionId));
            _story.CreatureDefeated(creature);
            _rust.Advance();
            if (!_context.IsOver)
            {
                _rewards.Offer(definition.Reward, winners);
            }
        }

        private void Abandon()
        {
            CreatureState creature = _context.FindCreature(Fight.CreatureKey);
            int healed = _context.DefinitionOf(creature).Willpower - creature.Willpower;
            creature.Willpower += healed;
            if (healed > 0)
            {
                _context.Emit(new CreatureWillpowerChanged(creature.Key, healed, creature.Willpower));
            }

            _context.Emit(new FightEnded(creature.Key));
            _context.State.Fight = null;
            _story.FightLost(creature.Key);
        }

        private void Leave(string heroId)
        {
            Fight.Participants.Remove(heroId);
            _context.Emit(new HeroLeftFight(heroId));
        }
    }
}
