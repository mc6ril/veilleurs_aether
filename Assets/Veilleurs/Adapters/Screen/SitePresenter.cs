using System.Collections.Generic;
using System.Linq;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    internal sealed class SitePresenter
    {
        private readonly ChronicleDefinition _chronicle;
        private readonly GameNames _names;

        public SitePresenter(ChronicleDefinition chronicle, GameNames names)
        {
            _chronicle = chronicle;
            _names = names;
        }

        public IReadOnlyList<SiteView> Sites(GameState state, string regionId, bool isMoverHere, ISet<string> commandIds)
        {
            string Offered(string commandId)
            {
                return isMoverHere && commandIds.Contains(commandId) ? commandId : null;
            }

            List<SiteView> sites = new List<SiteView>();
            if (_chronicle.Merchants.Any(merchant => merchant.RegionId == regionId))
            {
                sites.Add(new SiteView("marchand", "Marchand", null, string.Empty));
            }

            if (_chronicle.Wells.Any(well => well.RegionId == regionId))
            {
                bool isDried = state.DriedWells.Contains(regionId);
                sites.Add(new SiteView(isDried ? "puits-vide" : "puits", "Puits", Offered(CommandIds.Drink), "Boire"));
            }

            return sites;
        }

        public IEnumerable<string> Details(GameState state, string regionId)
        {
            foreach (OfferDefinition offer in _chronicle.Merchants.Where(merchant => merchant.RegionId == regionId).SelectMany(merchant => merchant.Offers))
            {
                yield return $"Marchand : {_names.Offer(offer.Id)} pour {offer.Price} or.";
            }

            foreach (WellDefinition well in _chronicle.Wells.Where(well => well.RegionId == regionId))
            {
                yield return state.DriedWells.Contains(regionId)
                    ? "Puits à sec. Il se remplit à l'aube."
                    : $"Puits : un héros peut y boire pour gagner {well.Willpower} de volonté. Un seul par jour.";
            }
        }
    }
}
