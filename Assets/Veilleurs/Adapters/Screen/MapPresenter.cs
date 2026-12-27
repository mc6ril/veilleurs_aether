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

        public MapPresenter(GameData data, GameNames names)
        {
            _data = data;
            _names = names;
            Dictionary<string, RegionLayout> layout = data.Layout.ToDictionary(region => region.Id);
            Links = data.Definition.Regions
                .SelectMany(region => region.Neighbors.Where(other => string.CompareOrdinal(region.Id, other) < 0).Select(other => (region.Id, other)))
                .Select(link => new LinkView(layout[link.Id].X, layout[link.Id].Y, layout[link.other].X, layout[link.other].Y))
                .ToList();
        }

        public IReadOnlyList<LinkView> Links { get; }

        public IReadOnlyList<RegionView> Regions(GameState state, string selectedRegionId)
        {
            Dictionary<string, int> costs = _data.Definition.Regions.ToDictionary(region => region.Id, region => region.EntryCost);
            return _data.Layout.Select(region => new RegionView(
                region.Id,
                _names.Region(region.Id),
                region.X,
                region.Y,
                region.IsPlace,
                costs[region.Id],
                state.Fogs.Contains(region.Id),
                region.Id == selectedRegionId,
                state.Heroes.Where(hero => hero.RegionId == region.Id).Select(hero => Token(hero.Id, _names.Hero(hero.Id))).ToList(),
                state.Creatures.Where(creature => creature.RegionId == region.Id).Select(creature => Token(creature.DefinitionId, _names.Creature(creature.DefinitionId))).ToList(),
                state.Items.Where(item => item.RegionId == region.Id).Select(item => Token(item.ItemId, _names.Item(item.ItemId))).ToList())).ToList();
        }

        public string Details(GameState state, string regionId)
        {
            if (regionId == null)
            {
                return "Touchez une région pour voir ce qu'elle contient.";
            }

            List<string> lines = new List<string> { _names.Region(regionId) };
            int cost = _data.Definition.Regions.Single(region => region.Id == regionId).EntryCost;
            if (cost > 1)
            {
                lines.Add($"Route abîmée : {cost} Cycles pour entrer.");
            }

            if (state.Fogs.Contains(regionId))
            {
                lines.Add("Brouillard : il se dissipe quand un héros s'y arrête.");
            }

            lines.AddRange(state.Creatures.Where(creature => creature.RegionId == regionId).Select(Describe));
            lines.AddRange(state.Items.Where(item => item.RegionId == regionId).Select(item => _names.Item(item.ItemId)));
            return string.Join("\n", lines);
        }

        private static TokenView Token(string id, string name)
        {
            return new TokenView(id, name.Split(' ', '\'').First(word => !Articles.Contains(word)).Substring(0, 1), name);
        }

        private string Describe(CreatureState creature)
        {
            CreatureDefinition definition = _data.Definition.Creatures.Single(candidate => candidate.Id == creature.DefinitionId);
            string movement = creature.Immobile ? "ne bouge pas" : "avance chaque nuit";
            return $"{_names.Creature(definition.Id)} : {definition.Dice}d{definition.Sides}, force {definition.Force}, "
                + $"volonté {creature.Willpower}/{definition.Willpower}, récompense {definition.Reward}, {movement}.";
        }
    }
}
