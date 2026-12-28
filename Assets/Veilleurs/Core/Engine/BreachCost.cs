using System;
using System.Linq;

namespace Veilleurs.Core
{
    public static class BreachCost
    {
        private const int Minimum = 1;

        public static int Of(ChronicleDefinition chronicle, GameState state, BreachDefinition breach)
        {
            int discount = chronicle.Companions.Where(companion => ItemPlace.RegionOf(state, companion.ItemId) == breach.RegionId).Sum(companion => companion.BreachDiscount);
            return Math.Max(Minimum, breach.ClosingCost - discount);
        }
    }
}
