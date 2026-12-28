using System;
using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed record ChronicleDefinition
    {
        public string Id { get; init; }

        public int Version { get; init; }

        public string CitadelId { get; init; }

        public string StartRegionId { get; init; }

        public int RustStart { get; init; }

        public int RustLimit { get; init; }

        public string ObjectiveId { get; init; }

        public IReadOnlyList<CreaturePlacement> Creatures { get; init; } = Array.Empty<CreaturePlacement>();

        public IReadOnlyList<ItemPlacement> Items { get; init; } = Array.Empty<ItemPlacement>();

        public IReadOnlyList<FogPlacement> Fogs { get; init; } = Array.Empty<FogPlacement>();

        public IReadOnlyList<MerchantDefinition> Merchants { get; init; } = Array.Empty<MerchantDefinition>();

        public IReadOnlyList<WellDefinition> Wells { get; init; } = Array.Empty<WellDefinition>();

        public IReadOnlyList<BreachDefinition> Breaches { get; init; } = Array.Empty<BreachDefinition>();

        public IReadOnlyList<CompanionDefinition> Companions { get; init; } = Array.Empty<CompanionDefinition>();

        public IReadOnlyList<EventDefinition> Events { get; init; } = Array.Empty<EventDefinition>();

        public VictoryCondition Victory { get; init; }

        public bool UsesGold => Merchants.Count > 0;
    }
}
