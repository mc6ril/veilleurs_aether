using System.Collections.Generic;
using System.Linq;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    internal sealed class CitadelPresenter
    {
        private readonly string _citadelId;
        private readonly MarchPlanner _marches;

        public CitadelPresenter(GameDefinition definition)
        {
            _citadelId = definition.Chronicle.CitadelId;
            _marches = new MarchPlanner(definition);
        }

        public bool IsCitadel(string regionId)
        {
            return regionId == _citadelId;
        }

        public SiteView Site(GameState state)
        {
            bool isInDanger = EnteringTonight(state).Count > state.Shields;
            return new SiteView(isInDanger ? "bouclier-danger" : "bouclier", state.Shields.ToString(), null, string.Empty);
        }

        public string Details(GameState state)
        {
            string rule = state.Shields > 0
                ? $"Il reste {FrenchText.Count(state.Shields, "bouclier")}. Une créature qui entre en brise un, puis disparaît. Sans bouclier, la suivante fait perdre la partie."
                : "Plus aucun bouclier : la prochaine créature qui entre fait perdre la partie.";
            return EnteringTonight(state).Count > state.Shields ? rule + " Et c'est pour cette nuit !" : rule;
        }

        public string Entry(GameState state, string creatureKey)
        {
            int rank = EnteringTonight(state).IndexOf(creatureKey);
            if (rank < 0)
            {
                return null;
            }

            return rank < state.Shields
                ? "Entre dans le Cœur-Citadelle cette nuit et brise un bouclier."
                : "Entre dans le Cœur-Citadelle cette nuit. Il n'y aura plus de bouclier : arrêtez-la, ou la partie est perdue !";
        }

        private List<string> EnteringTonight(GameState state)
        {
            return _marches.Forecast(state).Where(march => march.NextRegionId == _citadelId).Select(march => march.CreatureKey).ToList();
        }
    }
}
