using System.Collections.Generic;

namespace Veilleurs.Adapters
{
    internal sealed record MapFile(IReadOnlyList<MapRegion> Regions, IReadOnlyList<IReadOnlyList<string>> Links);
}
