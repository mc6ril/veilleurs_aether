namespace Veilleurs.Core
{
    internal sealed class ItemHandling
    {
        private readonly GameContext _context;
        private readonly Story _story;

        public ItemHandling(GameContext context, Story story)
        {
            _context = context;
            _story = story;
        }

        public Refusal Pick(HeroState hero, string itemId)
        {
            ItemState item = _context.State.Items.Find(candidate => candidate.ItemId == itemId && candidate.RegionId == hero.RegionId);
            if (item == null)
            {
                return Refusal.ItemNotHere;
            }

            _context.State.Items.Remove(item);
            hero.Items.Add(itemId);
            _context.Emit(new ItemPicked(hero.Id, itemId));
            _story.ItemPicked(hero, itemId);
            return Refusal.None;
        }

        public Refusal Drop(HeroState hero, string itemId)
        {
            if (!hero.Items.Remove(itemId))
            {
                return Refusal.ItemNotCarried;
            }

            _context.State.Items.Add(new ItemState { ItemId = itemId, RegionId = hero.RegionId });
            _context.Emit(new ItemDropped(hero.Id, itemId));
            return Refusal.None;
        }

        public Refusal Give(HeroState hero, string itemId, string receiverId)
        {
            HeroState receiver = _context.State.Heroes.Find(candidate => candidate.Id == receiverId);
            if (!hero.Items.Contains(itemId))
            {
                return Refusal.ItemNotCarried;
            }

            if (receiver == null || receiver == hero || receiver.RegionId != hero.RegionId)
            {
                return Refusal.HeroNotHere;
            }

            if (receiver.DayEnded)
            {
                return Refusal.DayEnded;
            }

            hero.Items.Remove(itemId);
            receiver.Items.Add(itemId);
            _context.Emit(new ItemGiven(hero.Id, receiver.Id, itemId));
            return Refusal.None;
        }
    }
}
