using System.Collections.Generic;

namespace Veilleurs.Adapters
{
    public sealed record HeroView(
        string Id,
        string Name,
        string Ability,
        string RegionId,
        string RegionName,
        int Willpower,
        int Force,
        int Gold,
        int Dice,
        int Cycles,
        int OvertimeUsed,
        bool DayEnded,
        bool IsSelected,
        IReadOnlyList<ItemView> Items);
}
