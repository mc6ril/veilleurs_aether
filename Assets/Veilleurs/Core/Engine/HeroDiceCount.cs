using System;

namespace Veilleurs.Core
{
    public static class HeroDiceCount
    {
        public const int FullDiceWillpower = 7;

        public static int Of(HeroDefinition hero, int willpower)
        {
            return willpower < FullDiceWillpower ? Math.Max(1, hero.Dice - 1) : hero.Dice;
        }
    }
}
