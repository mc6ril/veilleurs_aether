namespace Veilleurs.Core
{
    internal sealed class CreatureRoster
    {
        private readonly GameContext _context;

        public CreatureRoster(GameContext context)
        {
            _context = context;
        }

        public void Add(CreaturePlacement placement)
        {
            _context.State.Creatures.Add(new CreatureState
            {
                Key = placement.Key,
                DefinitionId = placement.CreatureId,
                RegionId = placement.RegionId,
                Immobile = placement.Immobile,
                Willpower = _context.CreatureDefinition(placement.CreatureId).Willpower
            });
            _context.Emit(new CreatureAppeared(placement.Key, placement.CreatureId, placement.RegionId));
        }
    }
}
