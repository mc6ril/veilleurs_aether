using UnityEngine.UIElements;

namespace Veilleurs.UI
{
    internal static class Blow
    {
        private const int Shown = 300;
        private const int ShakeStep = 60;
        private const int Shakes = 4;

        public static void Strike(VisualElement target, string kind, int delay)
        {
            VisualElement mark = Build.Box("coup");
            mark.AddToClassList("coup-" + kind);
            mark.pickingMode = PickingMode.Ignore;
            target.Add(mark);
            mark.schedule.Execute(() => mark.AddToClassList("coup-visible")).ExecuteLater(delay);
            mark.schedule.Execute(() => mark.RemoveFromClassList("coup-visible")).ExecuteLater(delay + Shown);
            for (int step = 0; step < Shakes; step++)
            {
                target.schedule.Execute(() => target.ToggleInClassList("secousse")).ExecuteLater(delay + (step * ShakeStep));
            }
        }
    }
}
