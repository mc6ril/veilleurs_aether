using System.Collections.Generic;
using System.Linq;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    internal sealed class MapPresenter
    {
        private static readonly string[] Articles = { "Le", "La", "L" };

        private readonly GameData _data;
        private readonly GameNames _names;
        private readonly SitePresenter _sites;
        private readonly MovePlanner _planner;
        private readonly MarchPlanner _marches;
        private readonly CitadelPresenter _citadel;

        public MapPresenter(GameData data, GameNames names)
        {
            _data = data;
            _names = names;
            _sites = new SitePresenter(data.Definition.Chronicle, names);
            _planner = new MovePlanner(new RegionGraph(data.Definition.Regions));
            _marches = new MarchPlanner(data.Definition);
            _citadel = new CitadelPresenter(data.Definition);
            Links = data.Definition.Regions
                .SelectMany(region => region.Neighbors.Where(other => string.CompareOrdinal(region.Id, other) < 0).Select(other => (region.Id, other)))
                .Select(link => new LinkView(link.Id, link.other))
                .ToList();
        }

        public IReadOnlyList<LinkView> Links { get; }

        public IReadOnlyList<RegionView> Regions(GameState state, HeroState mover, string pendingRegionId, ISet<string> commandIds)
        {
            Dictionary<string, int> costs = _data.Definition.Regions.ToDictionary(region => region.Id, region => region.EntryCost);
            IReadOnlyList<string> objectives = ObjectiveRegions(state);
            return _data.Layout.Select(region => new RegionView(
                region.Id,
                _names.Region(region.Id),
                region.X,
                region.Y,
                region.IsPlace,
                costs[region.Id],
                Details(state, region.Id),
                ToView(mover, region.Id),
                state.Fogs.Contains(region.Id),
                state.Heroes.Any(hero => hero.VisitedRegions.Contains(region.Id)),
                region.Id == pendingRegionId,
                objectives.Contains(region.Id),
                SitesOf(state, region.Id, mover, commandIds),
                state.Heroes.Where(hero => hero.RegionId == region.Id).Select(hero => Token(hero.Id, hero.Id, _names.Hero(hero.Id), null)).ToList(),
                SeenAt(state, region.Id).Select(creature => Token(creature.Key, creature.DefinitionId, _names.Creature(creature.DefinitionId), Offered(CommandIds.Attack(creature.Key), commandIds))).ToList(),
                state.Items.Where(item => item.RegionId == region.Id && !_names.IsCompanion(item.ItemId)).Select(item => ToToken(item.ItemId, region.Id, mover, commandIds)).ToList(),
                CompanionsAt(state, region.Id).Select(companion => ToToken(companion.ItemId, region.Id, mover, commandIds)).ToList())).ToList();
        }

        public IReadOnlyList<MarchView> Marches(GameState state)
        {
            return _marches.Forecast(state).Where(march => !state.Fogs.Contains(march.RegionId))
                .Select(march => new MarchView(march.RegionId, march.Path, march.Path.TakeWhile(step => step != march.NextRegionId).Count() + 1))
                .ToList();
        }

        private IReadOnlyList<SiteView> SitesOf(GameState state, string regionId, HeroState mover, ISet<string> commandIds)
        {
            IReadOnlyList<SiteView> sites = _sites.Sites(state, regionId, mover?.RegionId == regionId, commandIds);
            return _citadel.IsCitadel(regionId) ? sites.Append(_citadel.Site(state)).ToList() : sites;
        }

        private IReadOnlyList<string> ObjectiveRegions(GameState state)
        {
            List<string> unfinished = _names.ObjectiveRegions(state.ObjectiveId).Where(id => state.Fogs.Contains(id)
                || IsAwaitedAt(state, id)
                || state.OpenBreaches.Contains(id)
                || state.Creatures.Any(creature => creature.RegionId == id)
                || state.Items.Any(item => item.RegionId == id)).ToList();
            return unfinished.Count > 0 ? unfinished : new List<string> { _data.Definition.Chronicle.CitadelId };
        }

        private bool IsAwaitedAt(GameState state, string regionId)
        {
            return _data.Definition.Chronicle.Events.Any(item => item.Trigger is HeroEnteredTrigger entered
                && entered.RegionId == regionId
                && entered.ItemId == null
                && !state.TriggeredEvents.Contains(item.Id));
        }

        private static IEnumerable<CreatureState> SeenAt(GameState state, string regionId)
        {
            return state.Creatures.Where(creature => creature.RegionId == regionId && CreatureSight.IsSeen(state, creature));
        }

        private IEnumerable<CompanionDefinition> CompanionsAt(GameState state, string regionId)
        {
            return _data.Definition.Chronicle.Companions.Where(companion => ItemPlace.RegionOf(state, companion.ItemId) == regionId);
        }

        private TokenView ToToken(string itemId, string regionId, HeroState mover, ISet<string> commandIds)
        {
            return Token(itemId, itemId, _names.Item(itemId), regionId == mover?.RegionId ? Offered(CommandIds.Pick(itemId), commandIds) : null);
        }

        private static string Offered(string commandId, ISet<string> commandIds)
        {
            return commandIds.Contains(commandId) ? commandId : null;
        }

        private MoveView ToView(HeroState mover, string regionId)
        {
            if (mover == null || mover.RegionId == regionId)
            {
                return null;
            }

            MovePlan plan = _planner.Plan(mover, regionId);
            return plan.IsPossible ? new MoveView(plan.Cycles, plan.Overtime, plan.WillpowerCost, plan.Arrives, plan.Steps) : null;
        }

        private string Details(GameState state, string regionId)
        {
            List<string> lines = new List<string>();
            int cost = _data.Definition.Regions.Single(region => region.Id == regionId).EntryCost;
            if (cost > 1)
            {
                lines.Add($"Route abîmée : y entrer coûte {cost} Cycles.");
            }

            if (state.Fogs.Contains(regionId))
            {
                lines.Add("Du brouillard cache quelque chose, en bien ou en mal. Arrêtez-y un héros pour le savoir.");
            }

            if (_citadel.IsCitadel(regionId))
            {
                lines.Add(_citadel.Details(state));
            }

            lines.AddRange(_sites.Details(state, regionId));
            lines.AddRange(SeenAt(state, regionId).Select(creature => Describe(state, creature)));
            lines.AddRange(CompanionsAt(state, regionId).Select(Describe));
            lines.AddRange(state.Items.Where(item => item.RegionId == regionId && !_names.IsCompanion(item.ItemId)).Select(item => _names.Item(item.ItemId)));
            return string.Join("\n", lines);
        }

        private string MarchOf(GameState state, CreatureState creature)
        {
            MarchForecast march = _marches.Forecast(state).Single(forecast => forecast.CreatureKey == creature.Key);
            return _citadel.Entry(state, creature.Key)
                ?? $"Cette nuit, avance vers : {_names.Region(march.NextRegionId)}. Au Cœur-Citadelle au plus tard dans {FrenchText.Count(march.Path.Count, "nuit")}.";
        }

        private static TokenView Token(string key, string id, string name, string commandId)
        {
            return new TokenView(key, id, name.Split(' ', '\'').First(word => !Articles.Contains(word)).Substring(0, 1), name, commandId);
        }

        private string Describe(CompanionDefinition companion)
        {
            string help = companion.BreachDiscount > 0 ? $" À ses côtés, refermer une brèche coûte {FrenchText.Count(companion.BreachDiscount, "Cycle")} de moins." : string.Empty;
            return $"{_names.Item(companion.ItemId)} : un héros peut l'emmener.{help} Sans héros, fuit au Cœur-Citadelle si une créature arrive la nuit.";
        }

        private string Describe(GameState state, CreatureState creature)
        {
            CreatureDefinition definition = _data.Definition.Creatures.Single(candidate => candidate.Id == creature.DefinitionId);
            string movement = creature.Immobile ? "Reste sur place." : MarchOf(state, creature);
            return $"{_names.Creature(definition.Id)} : volonté {creature.Willpower} sur {definition.Willpower}, force {CreatureForce.Of(definition, creature)}, "
                + $"{definition.Dice} dés à {definition.Sides} faces. {movement} Victoire : {definition.Reward} points de récompense.";
        }
    }
}
