using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed class HeroState
    {
        public string Id { get; set; }

        public string RegionId { get; set; }

        public int Willpower { get; set; }

        public int Force { get; set; }

        public int Gold { get; set; }

        public int Cycles { get; set; }

        public int OvertimeUsed { get; set; }

        public bool DayEnded { get; set; }

        public List<string> Items { get; set; } = new List<string>();

        public List<string> VisitedRegions { get; set; } = new List<string>();

        public HeroState Copy()
        {
            HeroState copy = (HeroState)MemberwiseClone();
            copy.Items = new List<string>(Items);
            copy.VisitedRegions = new List<string>(VisitedRegions);
            return copy;
        }
    }
}
