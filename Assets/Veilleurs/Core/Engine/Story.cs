using System;
using System.Linq;

namespace Veilleurs.Core
{
    internal sealed class Story
    {
        private readonly GameContext _context;
        private readonly HeroCondition _condition;
        private readonly CreatureRoster _creatures;
        private readonly Purse _purse;

        public Story(GameContext context, HeroCondition condition, CreatureRoster creatures, Purse purse)
        {
            _context = context;
            _condition = condition;
            _creatures = creatures;
            _purse = purse;
        }

        public bool RustReached(int rust)
        {
            return Raise(trigger => trigger is RustReachedTrigger reached && reached.Rust == rust, null);
        }

        public bool HeroEntered(HeroState hero)
        {
            bool raised = Raise(
                trigger => trigger is HeroEnteredTrigger entered
                    && entered.RegionId == hero.RegionId
                    && (entered.ItemId == null || hero.Items.Contains(entered.ItemId)),
                hero);
            return ItemsMet() || raised;
        }

        public bool ItemsMet()
        {
            bool raised = false;
            foreach (ItemsMetTrigger met in _context.Chronicle.Events.Select(definition => definition.Trigger).OfType<ItemsMetTrigger>())
            {
                HeroState carrier = _context.State.Heroes.Find(hero => hero.Items.Contains(met.ItemId));
                if (carrier != null && carrier.RegionId == ItemPlace.RegionOf(_context.State, met.OtherItemId))
                {
                    raised |= Raise(trigger => trigger == met, carrier);
                }
            }

            return raised;
        }

        public bool CreatureDefeated(CreatureState creature)
        {
            return Raise(
                trigger => trigger is CreatureDefeatedTrigger defeated
                    && (defeated.CreatureKey == null || defeated.CreatureKey == creature.Key)
                    && (defeated.CreatureId == null || defeated.CreatureId == creature.DefinitionId),
                null);
        }

        public bool FightLost(string creatureKey)
        {
            return Raise(trigger => trigger is FightLostTrigger lost && lost.CreatureKey == creatureKey, null);
        }

        public bool CitadelReached(string creatureKey)
        {
            return Raise(trigger => trigger is CitadelReachedTrigger reached && (reached.CreatureKey == null || reached.CreatureKey == creatureKey), null);
        }

        public bool ItemPicked(HeroState hero, string itemId)
        {
            return Raise(trigger => trigger is ItemPickedTrigger picked && picked.ItemId == itemId, hero);
        }

        public bool FogRevealed(HeroState hero)
        {
            return Raise(trigger => trigger is FogRevealedTrigger revealed && revealed.RegionId == hero.RegionId, hero);
        }

        public bool BreachClosed(HeroState hero)
        {
            return Raise(trigger => trigger is BreachClosedTrigger closed && closed.RegionId == hero.RegionId, hero);
        }

        public void Apply(Effect effect, HeroState hero)
        {
            switch (effect)
            {
                case CreatureAppears creature:
                    _creatures.Add(creature.Placement);
                    break;
                case CreatureWeakens weakened:
                    _creatures.ChangeForce(weakened.CreatureKey, -weakened.Force);
                    break;
                case CreatureStrengthens strengthened:
                    _creatures.ChangeForce(strengthened.CreatureKey, strengthened.Force);
                    break;
                case CitadelGainsShield _:
                    _context.State.Shields++;
                    _context.Emit(new ShieldGained(_context.State.Shields));
                    break;
                case HeroesWin _:
                    _context.State.Status = GameStatus.Won;
                    _context.Emit(new GameWon());
                    break;
                case ItemAppears item:
                    _context.State.Items.Add(new ItemState { ItemId = item.ItemId, RegionId = item.RegionId });
                    _context.Emit(new ItemAppeared(item.ItemId, item.RegionId));
                    break;
                case ObjectiveChanges objective:
                    _context.State.ObjectiveId = objective.ObjectiveId;
                    _context.Emit(new ObjectiveChanged(objective.ObjectiveId));
                    break;
                case GoldFound gold:
                    _purse.Change(hero, gold.Amount);
                    break;
                case HeroGainsWillpower willpower:
                    _condition.ChangeWillpower(hero, willpower.Amount);
                    break;
                case HeroGainsForce force:
                    _condition.ChangeForce(hero, force.Amount);
                    break;
                case HeroReceivesItem received:
                    hero.Items.Add(received.ItemId);
                    _context.Emit(new ItemReceived(hero.Id, received.ItemId));
                    break;
                case HeroDeliversItem delivered:
                    hero.Items.Remove(delivered.ItemId);
                    _context.Emit(new ItemDelivered(hero.Id, delivered.ItemId));
                    break;
                default:
                    throw new ArgumentException("Effet inconnu : " + effect.GetType().Name, nameof(effect));
            }
        }

        private bool Raise(Func<Trigger, bool> matches, HeroState hero)
        {
            bool raised = false;
            foreach (EventDefinition definition in _context.Chronicle.Events.Where(candidate => matches(candidate.Trigger)))
            {
                if (_context.State.TriggeredEvents.Contains(definition.Id))
                {
                    continue;
                }

                raised = true;
                _context.State.TriggeredEvents.Add(definition.Id);
                _context.Emit(new EventTriggered(definition.Id));
                foreach (Effect effect in definition.Effects)
                {
                    Apply(effect, hero);
                }

                Raise(trigger => trigger is EventsCompletedTrigger completed
                    && completed.EventIds.All(_context.State.TriggeredEvents.Contains), null);
            }

            return raised;
        }
    }
}
