using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed record FogPlacement(string RegionId, IReadOnlyList<Effect> Effects);
}
