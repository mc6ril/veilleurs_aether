using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed record CreatureRolled(string CreatureKey, IReadOnlyList<int> Dice) : Fact;
}
