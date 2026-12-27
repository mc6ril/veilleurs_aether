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

        public IReadOnlyList<CreaturePlacement> Creatures { get; init; } = Array.Empty<CreaturePlacement>();
    }
}
