namespace Veilleurs.Core
{
    public static class ItemPlace
    {
        public static string RegionOf(GameState state, string itemId)
        {
            return state.Heroes.Find(hero => hero.Items.Contains(itemId))?.RegionId ?? state.Items.Find(item => item.ItemId == itemId)?.RegionId;
        }
    }
}
