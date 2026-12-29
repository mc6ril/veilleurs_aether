namespace Veilleurs.Core
{
    public static class CreatureSight
    {
        public static bool IsSeen(GameState state, CreatureState creature)
        {
            return !state.Fogs.Contains(creature.RegionId);
        }
    }
}
