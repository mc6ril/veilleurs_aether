using System.Linq;

namespace Veilleurs.Core
{
    internal sealed class WellDrinking
    {
        private readonly GameContext _context;
        private readonly HeroCondition _condition;

        public WellDrinking(GameContext context, HeroCondition condition)
        {
            _context = context;
            _condition = condition;
        }

        public Refusal Drink(HeroState hero)
        {
            WellDefinition well = _context.Chronicle.Wells.FirstOrDefault(candidate => candidate.RegionId == hero.RegionId);
            if (well == null)
            {
                return Refusal.NoWellHere;
            }

            if (_context.State.DriedWells.Contains(well.RegionId))
            {
                return Refusal.WellDried;
            }

            if (hero.Willpower == HeroCondition.MaximumWillpower)
            {
                return Refusal.WillpowerFull;
            }

            _context.State.DriedWells.Add(well.RegionId);
            _context.Emit(new WellDrunk(hero.Id, well.RegionId));
            _condition.ChangeWillpower(hero, well.Willpower);
            return Refusal.None;
        }

        public void Refill()
        {
            _context.State.DriedWells.Clear();
        }
    }
}
