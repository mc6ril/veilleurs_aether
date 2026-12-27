using System;

namespace Veilleurs.Core
{
    public static class HeroCycles
    {
        public const int PerDay = 6;
        public const int OvertimePerDay = 3;
        public const int OvertimeWillpowerCost = 2;

        public static int OvertimeFor(HeroState hero, int cycles)
        {
            return Math.Max(0, cycles - hero.Cycles);
        }

        public static bool CanPay(HeroState hero, int cycles)
        {
            int overtime = OvertimeFor(hero, cycles);
            return hero.OvertimeUsed + overtime <= OvertimePerDay
                && hero.Willpower > overtime * OvertimeWillpowerCost;
        }
    }
}
