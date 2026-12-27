using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed record HeroRolled(string HeroId, IReadOnlyList<int> FirstDice, IReadOnlyList<int> Dice) : Fact;
}
