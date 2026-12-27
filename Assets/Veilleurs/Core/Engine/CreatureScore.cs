using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    public static class CreatureScore
    {
        public static int Of(CreatureDefinition creature, IReadOnlyList<int> dice)
        {
            return SumOf(dice, CountedValue(dice)) + creature.Force;
        }

        public static int CountedValue(IReadOnlyList<int> dice)
        {
            return dice.Distinct().OrderByDescending(value => SumOf(dice, value)).ThenByDescending(value => value).First();
        }

        private static int SumOf(IReadOnlyList<int> dice, int value)
        {
            return dice.Count(die => die == value) * value;
        }
    }
}
