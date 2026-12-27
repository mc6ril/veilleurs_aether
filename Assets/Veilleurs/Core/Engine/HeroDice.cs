using System;
using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    internal sealed class HeroDice
    {
        private const int Sides = 6;
        private const int ForgeronMinimum = 3;

        private readonly GameContext _context;
        private readonly HeroCondition _condition;

        public HeroDice(GameContext context, HeroCondition condition)
        {
            _context = context;
            _condition = condition;
        }

        public HeroRollState Roll(HeroState hero)
        {
            List<int> first = Enumerable.Range(0, _condition.DiceCount(hero)).Select(_ => _context.Dice.Roll(Sides)).ToList();
            bool rerolls = _context.DefinitionOf(hero).Ability == HeroAbility.RerollOnes;
            List<int> dice = first.Select(value => rerolls && value == 1 ? _context.Dice.Roll(Sides) : value).ToList();
            _context.Emit(new HeroRolled(hero.Id, first, new List<int>(dice)));
            return new HeroRollState { HeroId = hero.Id, Dice = dice };
        }

        public int Flip(HeroRollState roll, int dieIndex)
        {
            roll.Dice[dieIndex] = DieFlip.Opposite(roll.Dice[dieIndex]);
            return roll.Dice[dieIndex];
        }

        public int Score(HeroRollState roll)
        {
            HeroState hero = _context.Hero(roll.HeroId);
            int best = roll.Dice.Max();
            bool hasMinimum = _context.DefinitionOf(hero).Ability == HeroAbility.DiceCountAtLeastThree;
            return hero.Force + (hasMinimum ? Math.Max(ForgeronMinimum, best) : best);
        }
    }
}
