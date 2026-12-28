using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    internal sealed class EffectPicker
    {
        private readonly string _citadelId;

        public EffectPicker(string citadelId)
        {
            _citadelId = citadelId;
        }

        public EffectView Of(Fact fact)
        {
            switch (fact)
            {
                case FogRevealed fog:
                    return new EffectView("brume", fog.RegionId);
                case CreatureAppeared appeared:
                    return new EffectView("apparition", appeared.RegionId);
                case CreatureDefeated defeated:
                    return new EffectView("victoire", defeated.RegionId);
                case BreachClosed closed:
                    return new EffectView("fermeture", closed.RegionId);
                case WellDrunk drunk:
                    return new EffectView("source", drunk.RegionId);
                case ShieldBroken _:
                    return new EffectView("bris", _citadelId);
                case ShieldGained _:
                    return new EffectView("abri", _citadelId);
                default:
                    return null;
            }
        }
    }
}
