namespace Veilleurs.Core
{
    public sealed class ItemState
    {
        public string ItemId { get; set; }

        public string RegionId { get; set; }

        public ItemState Copy()
        {
            return (ItemState)MemberwiseClone();
        }
    }
}
