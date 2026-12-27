using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    public sealed class FightState
    {
        public string CreatureKey { get; set; }

        public FightPhase Phase { get; set; }

        public int Round { get; set; }

        public List<string> Participants { get; set; } = new List<string>();

        public List<string> Awaited { get; set; } = new List<string>();

        public List<HeroRollState> Rolls { get; set; } = new List<HeroRollState>();

        public FightState Copy()
        {
            FightState copy = (FightState)MemberwiseClone();
            copy.Participants = new List<string>(Participants);
            copy.Awaited = new List<string>(Awaited);
            copy.Rolls = Rolls.Select(roll => roll.Copy()).ToList();
            return copy;
        }
    }
}
