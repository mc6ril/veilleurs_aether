using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class SeededDiceTests
    {
        [Test]
        public void The_same_seed_gives_the_same_rolls()
        {
            Assert.That(Rolls(new SeededDice(42)), Is.EqualTo(Rolls(new SeededDice(42))));
            Assert.That(Rolls(new SeededDice(42)), Is.Not.EqualTo(Rolls(new SeededDice(43))));
        }

        [Test]
        public void Dice_resume_from_their_saved_state()
        {
            SeededDice dice = new SeededDice(42);
            Rolls(dice);
            SeededDice resumed = new SeededDice(dice.State);

            Assert.That(Rolls(resumed), Is.EqualTo(Rolls(dice)));
        }

        [TestCase(6)]
        [TestCase(8)]
        public void Every_face_comes_up_evenly(int sides)
        {
            SeededDice dice = new SeededDice(7);
            int[] counts = Enumerable.Range(0, 60000).Select(_ => dice.Roll(sides)).GroupBy(value => value)
                .OrderBy(group => group.Key).Select(group => group.Count()).ToArray();

            Assert.That(counts.Length, Is.EqualTo(sides));
            Assert.That(counts, Is.All.InRange(60000 / sides * 0.95, 60000 / sides * 1.05));
        }

        private static int[] Rolls(IDice dice)
        {
            return Enumerable.Range(0, 50).Select(_ => dice.Roll(6)).ToArray();
        }
    }
}
