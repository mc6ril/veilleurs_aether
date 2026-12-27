using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed record MovePlan(IReadOnlyList<string> Steps, int Cycles, int Overtime, bool Arrives)
    {
        public bool IsPossible => Steps.Count > 0;

        public int WillpowerCost => Overtime * HeroCycles.OvertimeWillpowerCost;
    }
}
