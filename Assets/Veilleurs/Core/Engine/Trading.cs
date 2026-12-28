using System.Linq;

namespace Veilleurs.Core
{
    internal sealed class Trading
    {
        private readonly GameContext _context;
        private readonly Purse _purse;
        private readonly Story _story;

        public Trading(GameContext context, Purse purse, Story story)
        {
            _context = context;
            _purse = purse;
            _story = story;
        }

        public Refusal Buy(HeroState hero, string offerId)
        {
            OfferDefinition offer = _context.Chronicle.Merchants.Where(merchant => merchant.RegionId == hero.RegionId)
                .SelectMany(merchant => merchant.Offers).FirstOrDefault(candidate => candidate.Id == offerId);
            if (offer == null)
            {
                return Refusal.OfferNotHere;
            }

            if (hero.Gold < offer.Price)
            {
                return Refusal.NotEnoughGold;
            }

            _context.Emit(new OfferBought(hero.Id, offer.Id));
            _purse.Change(hero, -offer.Price);
            foreach (Effect effect in offer.Effects)
            {
                _story.Apply(effect, hero);
            }

            return Refusal.None;
        }
    }
}
