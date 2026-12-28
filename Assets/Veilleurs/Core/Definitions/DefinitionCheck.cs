using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    public sealed class DefinitionCheck
    {
        private readonly GameDefinition _definition;
        private readonly HashSet<string> _regions;
        private readonly HashSet<string> _items;
        private readonly HashSet<string> _creatureKeys;
        private readonly List<DefinitionProblem> _problems = new List<DefinitionProblem>();

        public DefinitionCheck(GameDefinition definition)
        {
            _definition = definition;
            _regions = new HashSet<string>(definition.Regions.Select(region => region.Id));
            List<Effect> effects = Chronicle.Fogs.SelectMany(fog => fog.Effects)
                .Concat(Chronicle.Events.SelectMany(definedEvent => definedEvent.Effects))
                .Concat(Offers.SelectMany(offer => offer.Effects)).ToList();
            _items = new HashSet<string>(Chronicle.Items.Select(item => item.ItemId)
                .Concat(effects.OfType<ItemAppears>().Select(effect => effect.ItemId))
                .Concat(effects.OfType<HeroReceivesItem>().Select(effect => effect.ItemId)));
            _creatureKeys = new HashSet<string>(Chronicle.Creatures.Select(creature => creature.Key)
                .Concat(effects.OfType<CreatureAppears>().Select(effect => effect.Placement.Key)));
        }

        private ChronicleDefinition Chronicle => _definition.Chronicle;

        private IEnumerable<OfferDefinition> Offers => Chronicle.Merchants.SelectMany(merchant => merchant.Offers);

        public IReadOnlyList<DefinitionProblem> Problems()
        {
            _problems.Clear();
            CheckRegions();
            CheckPlacements();
            CheckEvents();
            CheckVictory();
            CheckDuplicates();
            return _problems.ToList();
        }

        private void CheckRegions()
        {
            foreach (RegionDefinition region in _definition.Regions)
            {
                foreach (string neighbor in region.Neighbors)
                {
                    CheckRegion(neighbor);
                    if (_definition.Regions.Any(other => other.Id == neighbor && !other.Neighbors.Contains(region.Id)))
                    {
                        Report(DefinitionProblemKind.OneWayLink, region.Id + " → " + neighbor);
                    }
                }
            }

            CheckRegion(Chronicle.CitadelId);
            CheckRegion(Chronicle.StartRegionId);
            if (!_regions.Contains(Chronicle.StartRegionId))
            {
                return;
            }

            RegionGraph graph = new RegionGraph(_definition.Regions);
            foreach (string region in _definition.Regions.Select(region => region.Id).Where(id => id != Chronicle.StartRegionId))
            {
                if (graph.ShortestPath(Chronicle.StartRegionId, region).Count == 0)
                {
                    Report(DefinitionProblemKind.UnreachableRegion, region);
                }
            }
        }

        private void CheckPlacements()
        {
            foreach (CreaturePlacement creature in Chronicle.Creatures)
            {
                CheckCreature(creature);
            }

            foreach (ItemPlacement item in Chronicle.Items)
            {
                CheckRegion(item.RegionId);
            }

            foreach (FogPlacement fog in Chronicle.Fogs)
            {
                CheckRegion(fog.RegionId);
                CheckEffects(fog.Effects);
            }

            foreach (string regionId in Chronicle.Merchants.Select(merchant => merchant.RegionId).Concat(Chronicle.Wells.Select(well => well.RegionId)))
            {
                CheckRegion(regionId);
            }

            foreach (BreachDefinition breach in Chronicle.Breaches)
            {
                CheckRegion(breach.RegionId);
                CheckCreatureId(breach.CreatureId);
            }

            foreach (CompanionDefinition companion in Chronicle.Companions)
            {
                CheckItem(companion.ItemId);
            }

            CheckEffects(Offers.SelectMany(offer => offer.Effects));
        }

        private void CheckEvents()
        {
            foreach (EventDefinition definedEvent in Chronicle.Events)
            {
                CheckTrigger(definedEvent.Trigger);
                CheckEffects(definedEvent.Effects);
                if (!HasHero(definedEvent.Trigger) && definedEvent.Effects.Any(effect => effect is HeroEffect))
                {
                    Report(DefinitionProblemKind.EffectWithoutHero, definedEvent.Id);
                }
            }
        }

        private void CheckTrigger(Trigger trigger)
        {
            switch (trigger)
            {
                case HeroEnteredTrigger entered:
                    CheckRegion(entered.RegionId);
                    CheckItem(entered.ItemId);
                    break;
                case ItemPickedTrigger picked:
                    CheckItem(picked.ItemId);
                    break;
                case ItemsMetTrigger met:
                    CheckItem(met.ItemId);
                    CheckItem(met.OtherItemId);
                    break;
                case FogRevealedTrigger revealed when Chronicle.Fogs.All(fog => fog.RegionId != revealed.RegionId):
                    Report(DefinitionProblemKind.MissingFog, revealed.RegionId);
                    break;
                case CreatureDefeatedTrigger defeated:
                    CheckCreatureKey(defeated.CreatureKey);
                    CheckCreatureId(defeated.CreatureId);
                    break;
                case BreachClosedTrigger closed when Chronicle.Breaches.All(breach => breach.RegionId != closed.RegionId):
                    Report(DefinitionProblemKind.MissingBreach, closed.RegionId);
                    break;
                case FightLostTrigger lost:
                    CheckCreatureKey(lost.CreatureKey);
                    break;
                case CitadelReachedTrigger reached:
                    CheckCreatureKey(reached.CreatureKey);
                    break;
                case EventsCompletedTrigger completed:
                    foreach (string id in completed.EventIds.Where(id => Chronicle.Events.All(other => other.Id != id)))
                    {
                        Report(DefinitionProblemKind.UnknownEvent, id);
                    }

                    break;
            }
        }

        private void CheckEffects(IEnumerable<Effect> effects)
        {
            foreach (Effect effect in effects)
            {
                if (effect is CreatureAppears creature)
                {
                    CheckCreature(creature.Placement);
                }
                else if (effect is ItemAppears item)
                {
                    CheckRegion(item.RegionId);
                }
                else if (effect is CreatureWeakens weakened)
                {
                    CheckCreatureKey(weakened.CreatureKey);
                }
                else if (effect is CreatureStrengthens strengthened)
                {
                    CheckCreatureKey(strengthened.CreatureKey);
                }
                else if (effect is HeroDeliversItem delivered)
                {
                    CheckItem(delivered.ItemId);
                }
            }
        }

        private void CheckVictory()
        {
            if (Chronicle.Victory != null)
            {
                CheckRegion(Chronicle.Victory.RegionId);
                CheckItem(Chronicle.Victory.ItemId);
            }
        }

        private void CheckDuplicates()
        {
            IEnumerable<IEnumerable<string>> families = new[]
            {
                _definition.Regions.Select(region => region.Id),
                _definition.Heroes.Select(hero => hero.Id),
                _definition.Creatures.Select(creature => creature.Id),
                Chronicle.Fogs.Select(fog => fog.RegionId),
                Chronicle.Merchants.Select(merchant => merchant.RegionId),
                Offers.Select(offer => offer.Id),
                Chronicle.Wells.Select(well => well.RegionId),
                Chronicle.Breaches.Select(breach => breach.RegionId),
                Chronicle.Companions.Select(companion => companion.ItemId),
                Chronicle.Events.Select(definedEvent => definedEvent.Id)
            };
            foreach (string id in families.SelectMany(ids => ids.GroupBy(id => id).Where(group => group.Count() > 1).Select(group => group.Key)))
            {
                Report(DefinitionProblemKind.DuplicateId, id);
            }
        }

        private static bool HasHero(Trigger trigger)
        {
            return trigger is HeroEnteredTrigger || trigger is ItemPickedTrigger || trigger is ItemsMetTrigger || trigger is FogRevealedTrigger || trigger is BreachClosedTrigger;
        }

        private void CheckCreature(CreaturePlacement creature)
        {
            CheckRegion(creature.RegionId);
            CheckCreatureId(creature.CreatureId);
        }

        private void CheckRegion(string regionId)
        {
            if (regionId == null || !_regions.Contains(regionId))
            {
                Report(DefinitionProblemKind.UnknownRegion, regionId);
            }
        }

        private void CheckItem(string itemId)
        {
            if (itemId != null && !_items.Contains(itemId))
            {
                Report(DefinitionProblemKind.UnobtainableItem, itemId);
            }
        }

        private void CheckCreatureKey(string key)
        {
            if (key != null && !_creatureKeys.Contains(key))
            {
                Report(DefinitionProblemKind.UnknownCreature, key);
            }
        }

        private void CheckCreatureId(string creatureId)
        {
            if (creatureId != null && _definition.Creatures.All(creature => creature.Id != creatureId))
            {
                Report(DefinitionProblemKind.UnknownCreature, creatureId);
            }
        }

        private void Report(DefinitionProblemKind kind, string elementId)
        {
            _problems.Add(new DefinitionProblem(kind, elementId));
        }
    }
}
