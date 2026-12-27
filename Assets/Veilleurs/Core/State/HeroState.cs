namespace Veilleurs.Core
{
    public sealed class HeroState
    {
        public string Id { get; set; }

        public string RegionId { get; set; }

        public int Willpower { get; set; }

        public int Force { get; set; }

        public int Cycles { get; set; }

        public int OvertimeUsed { get; set; }

        public bool DayEnded { get; set; }

        public HeroState Copy()
        {
            return (HeroState)MemberwiseClone();
        }
    }
}
