using System.Linq;

namespace Veilleurs.Core
{
    internal sealed class FogReveal
    {
        private readonly GameContext _context;
        private readonly Story _story;

        public FogReveal(GameContext context, Story story)
        {
            _context = context;
            _story = story;
        }

        public void Reveal(HeroState hero)
        {
            if (_context.IsOver || !_context.State.Fogs.Remove(hero.RegionId))
            {
                return;
            }

            _context.Emit(new FogRevealed(hero.Id, hero.RegionId));
            foreach (Effect effect in _context.Chronicle.Fogs.Single(fog => fog.RegionId == hero.RegionId).Effects)
            {
                _story.Apply(effect, hero);
            }

            _story.FogRevealed(hero);
        }
    }
}
