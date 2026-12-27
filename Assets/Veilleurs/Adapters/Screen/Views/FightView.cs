using System.Collections.Generic;

namespace Veilleurs.Adapters
{
    public sealed record FightView(
        string CreatureId,
        string CreatureName,
        int CreatureWillpower,
        int CreatureMaximumWillpower,
        int CreatureForce,
        int CreatureLoss,
        IReadOnlyList<int> CreatureDice,
        int CreatureCountedValue,
        int CreatureScore,
        int HeroScore,
        int Round,
        bool IsOver,
        string Status,
        IReadOnlyList<FighterView> Fighters);
}
