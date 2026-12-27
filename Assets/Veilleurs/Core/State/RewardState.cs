using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed class RewardState
    {
        public int Amount { get; set; }

        public List<string> HeroIds { get; set; } = new List<string>();

        public RewardState Copy()
        {
            return new RewardState { Amount = Amount, HeroIds = new List<string>(HeroIds) };
        }
    }
}
