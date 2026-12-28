using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    internal sealed class Companions
    {
        private readonly GameContext _context;

        public Companions(GameContext context)
        {
            _context = context;
        }

        public void Flee()
        {
            List<string> threatened = _context.Chronicle.Companions.Select(companion => companion.ItemId).Where(IsAloneWithCreature).ToList();
            foreach (string itemId in threatened)
            {
                string from = ItemPlace.RegionOf(_context.State, itemId);
                _context.State.Items.RemoveAll(item => item.ItemId == itemId);
                _context.State.Items.Add(new ItemState { ItemId = itemId, RegionId = _context.Chronicle.CitadelId });
                _context.Emit(new CompanionFled(itemId, from));
            }
        }

        private bool IsAloneWithCreature(string itemId)
        {
            string regionId = ItemPlace.RegionOf(_context.State, itemId);
            return _context.State.Creatures.Exists(creature => creature.RegionId == regionId) && _context.State.Heroes.All(hero => hero.RegionId != regionId);
        }
    }
}
