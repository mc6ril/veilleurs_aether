using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    internal sealed class EffectPicker
    {
        private readonly string _citadelId;
        private readonly GameNames _names;

        public EffectPicker(string citadelId, GameNames names)
        {
            _names = names;
            _citadelId = citadelId;
        }

        public EffectView Of(Fact fact)
        {
            switch (fact)
            {
                case CreatureAppeared appeared:
                    return Appearance(appeared.RegionId);
                case CreatureMoved moved when _names.IsHidden(moved.FromRegionId):
                    return Appearance(moved.ToRegionId);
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

        private EffectView Appearance(string regionId)
        {
            return _names.IsHidden(regionId) ? null : new EffectView("apparition", regionId);
        }
    }
}
