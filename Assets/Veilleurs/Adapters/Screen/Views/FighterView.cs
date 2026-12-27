using System.Collections.Generic;

namespace Veilleurs.Adapters
{
    public sealed record FighterView(
        string HeroId,
        string Name,
        int Force,
        int Willpower,
        int Loss,
        IReadOnlyList<int> Dice,
        int Score,
        string Status);
}
