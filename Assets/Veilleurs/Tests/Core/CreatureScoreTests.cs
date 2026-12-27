using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class CreatureScoreTests
    {
        private static readonly CreatureDefinition Creature = World.Line("a").Definition().Creatures[0];

        [TestCase(new[] { 2, 5 }, 5, 5)]
        [TestCase(new[] { 4, 4 }, 4, 8)]
        [TestCase(new[] { 3, 3, 3, 8 }, 3, 9)]
        [TestCase(new[] { 1, 1, 6 }, 6, 6)]
        [TestCase(new[] { 3, 3, 6 }, 6, 6)]
        public void R5_6_Identical_dice_of_a_creature_add_up(int[] dice, int counted, int sum)
        {
            Assert.That(CreatureScore.CountedValue(dice), Is.EqualTo(counted));
            Assert.That(CreatureScore.Of(Creature.Force, dice), Is.EqualTo(sum + Creature.Force));
        }
    }
}
