using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed class HeroRollState
    {
        public string HeroId { get; set; }

        public List<int> Dice { get; set; } = new List<int>();

        public HeroRollState Copy()
        {
            return new HeroRollState { HeroId = HeroId, Dice = new List<int>(Dice) };
        }
    }
}
