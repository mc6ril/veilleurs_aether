using System;
using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    public static class HeroScore
    {
        private const int ForgeronMinimum = 3;

        public static int Of(HeroDefinition hero, int force, IReadOnlyList<int> dice)
        {
            int best = dice.Max();
            return force + (hero.Ability == HeroAbility.DiceCountAtLeastThree ? Math.Max(ForgeronMinimum, best) : best);
        }
    }
}
