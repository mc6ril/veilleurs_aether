using System.Collections.Generic;

namespace Veilleurs.Adapters
{
    public sealed record DiceRollView(string HeroId, string Name, int Force, IReadOnlyList<int> Dice);
}
