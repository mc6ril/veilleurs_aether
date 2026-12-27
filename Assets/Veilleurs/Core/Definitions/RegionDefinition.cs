using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed record RegionDefinition(string Id, int EntryCost, IReadOnlyList<string> Neighbors);
}
