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
        string Details,
        MoveView Move,
        bool HasFog,
        bool IsVisited,
        bool IsAwaitingConfirmation,
        bool IsObjective,
        IReadOnlyList<SiteView> Sites,
        IReadOnlyList<TokenView> Heroes,
        IReadOnlyList<TokenView> Creatures,
        IReadOnlyList<TokenView> Items,
        IReadOnlyList<TokenView> Companions);
}
