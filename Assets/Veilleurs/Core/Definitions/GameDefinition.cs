using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed record GameDefinition(
        IReadOnlyList<RegionDefinition> Regions,
        IReadOnlyList<HeroDefinition> Heroes,
        ChronicleDefinition Chronicle);
}
