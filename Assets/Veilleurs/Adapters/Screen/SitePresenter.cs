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
                sites.Add(new SiteView(isDried ? "puits-vide" : "puits", isDried ? "À sec" : $"+{WillpowerOf(regionId)}", Offered(CommandIds.Drink), $"Boire +{WillpowerOf(regionId)}"));
            }

            if (state.OpenBreaches.Contains(regionId))
            {
                bool rumbles = state.RumblingBreach == regionId;
                sites.Add(new SiteView(rumbles ? "breche-gronde" : "breche", rumbles ? "Brèche !" : "Brèche", Offered(CommandIds.CloseBreach), "Refermer"));
            }

            return sites;
        }

        private int WillpowerOf(string regionId)
        {
            return _chronicle.Wells.Single(well => well.RegionId == regionId).Willpower;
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

            foreach (BreachDefinition breach in _chronicle.Breaches.Where(breach => state.OpenBreaches.Contains(breach.RegionId) && breach.RegionId == regionId))
            {
                string creature = FrenchText.Inside(_names.Creature(breach.CreatureId));
                yield return (state.RumblingBreach == regionId ? $"La brèche gronde : {creature} en sortira cette nuit. " : "Brèche ouverte, calme pour cette nuit. ")
                    + $"Un héros la referme pour {FrenchText.Count(BreachCost.Of(_chronicle, state, breach), "Cycle")}, si aucune créature ne la garde.";
            }
        }
    }
}
