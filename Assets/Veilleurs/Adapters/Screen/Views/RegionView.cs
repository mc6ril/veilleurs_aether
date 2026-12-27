using System.Collections.Generic;

namespace Veilleurs.Adapters
{
    public sealed record RegionView(
        string Id,
        string Name,
        int X,
        int Y,
        bool IsPlace,
        int EntryCost,
        bool HasFog,
        bool IsSelected,
        IReadOnlyList<TokenView> Heroes,
        IReadOnlyList<TokenView> Creatures,
        IReadOnlyList<TokenView> Items);
}
