using System.Collections.Generic;

namespace Veilleurs.Adapters
{
    public sealed record FightView(
        string CreatureName,
        int CreatureWillpower,
        int CreatureMaximumWillpower,
        int CreatureForce,
        int Round,
        bool IsOver,
        string Status,
        IReadOnlyList<DiceRollView> HeroRolls,
        IReadOnlyList<int> CreatureDice);
}
