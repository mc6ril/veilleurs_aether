using System;

namespace Veilleurs.Core
{
    internal sealed class HeroCondition
    {
        public const int CyclesPerDay = 6;
        public const int StartingWillpower = 7;
        public const int StartingForce = 2;

        private const int MaximumWillpower = 20;
        private const int FullDiceWillpower = 7;
        private const int WillpowerAfterFall = 3;
        private const int MinimumForce = 1;
        private const int OvertimePerDay = 3;
        private const int OvertimeWillpowerCost = 2;

        private readonly GameContext _context;

        public HeroCondition(GameContext context)
        {
            _context = context;
        }

        public bool CanPay(HeroState hero, int cycles)
        {
            int overtime = Math.Max(0, cycles - hero.Cycles);
            return hero.OvertimeUsed + overtime <= OvertimePerDay
                && hero.Willpower > overtime * OvertimeWillpowerCost;
        }

        public void Pay(HeroState hero, int cycles)
        {
            int overtime = Math.Max(0, cycles - hero.Cycles);
            hero.Cycles -= cycles - overtime;
            hero.OvertimeUsed += overtime;
            _context.Emit(new CyclesSpent(hero.Id, cycles - overtime, overtime));
            ChangeWillpower(hero, -overtime * OvertimeWillpowerCost);
        }

        public void ChangeWillpower(HeroState hero, int delta)
        {
            int willpower = Math.Min(MaximumWillpower, Math.Max(0, hero.Willpower + delta));
            int change = willpower - hero.Willpower;
            if (change == 0)
            {
                return;
            }

            hero.Willpower = willpower;
            _context.Emit(new HeroWillpowerChanged(hero.Id, change, willpower));
        }

        public int DiceCount(HeroState hero)
        {
            int dice = _context.DefinitionOf(hero).Dice;
            return hero.Willpower < FullDiceWillpower ? Math.Max(1, dice - 1) : dice;
        }

        public void ChangeForce(HeroState hero, int delta)
        {
            int force = Math.Max(MinimumForce, hero.Force + delta);
            int change = force - hero.Force;
            if (change == 0)
            {
                return;
            }

            hero.Force = force;
            _context.Emit(new HeroForceChanged(hero.Id, change, force));
        }

        public void Fall(HeroState hero)
        {
            _context.Emit(new HeroFell(hero.Id));
            ChangeForce(hero, -1);
            ChangeWillpower(hero, WillpowerAfterFall);
        }

        public void EndDay(HeroState hero)
        {
            hero.DayEnded = true;
            _context.Emit(new HeroDayEnded(hero.Id));
        }

        public void StartDay(HeroState hero)
        {
            hero.Cycles = CyclesPerDay;
            hero.OvertimeUsed = 0;
            hero.DayEnded = false;
        }
    }
}
