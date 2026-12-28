using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed record MarchForecast(string CreatureKey, string RegionId, IReadOnlyList<string> Path, string NextRegionId);
}
