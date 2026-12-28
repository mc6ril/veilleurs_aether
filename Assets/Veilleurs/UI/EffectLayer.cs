using UnityEngine.UIElements;
using Veilleurs.Adapters;

namespace Veilleurs.UI
{
    internal sealed class EffectLayer
    {
        private const int Start = 40;
        private const int Lifetime = 1200;

        public EffectLayer()
        {
            Root.pickingMode = PickingMode.Ignore;
        }

        public VisualElement Root { get; } = Build.Box("couche");

        public void Play(EffectView effect, RegionView region)
        {
            VisualElement picture = Build.Box("effet");
            picture.AddToClassList("effet-" + effect.Kind);
            picture.pickingMode = PickingMode.Ignore;
            picture.style.left = Length.Percent(region.X);
            picture.style.top = Length.Percent(region.Y);
            Root.Add(picture);
            picture.schedule.Execute(() => picture.AddToClassList("effet-fini")).ExecuteLater(Start);
            picture.schedule.Execute(picture.RemoveFromHierarchy).ExecuteLater(Lifetime);
        }
    }
}
