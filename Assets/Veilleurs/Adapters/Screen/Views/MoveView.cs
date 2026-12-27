using System.Collections.Generic;

namespace Veilleurs.Adapters
{
    public sealed record MoveView(int Cycles, int Overtime, int WillpowerCost, bool Arrives, IReadOnlyList<string> Steps)
    {
        public bool NeedsConfirmation => Overtime > 0 || !Arrives;
    }
}
