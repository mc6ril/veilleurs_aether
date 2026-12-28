namespace Veilleurs.Core
{
    internal static class Meeting
    {
        public static Refusal Check(HeroState giver, HeroState receiver)
        {
            if (receiver == null || receiver == giver || receiver.RegionId != giver.RegionId)
            {
                return Refusal.HeroNotHere;
            }

            return receiver.DayEnded ? Refusal.DayEnded : Refusal.None;
        }
    }
}
