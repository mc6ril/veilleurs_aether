using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Veilleurs.UI
{
    internal sealed class PawnSlide
    {
        private const int Start = 40;

        private readonly Dictionary<string, Vector2> _places = new Dictionary<string, Vector2>();

        public void Follow(VisualElement pawn, string key, Vector2 place)
        {
            bool isKnown = _places.TryGetValue(key, out Vector2 former);
            _places[key] = place;
            if (!isKnown || former == place)
            {
                return;
            }

            Vector2 gap = former - place;
            pawn.style.translate = new Translate(gap.x, gap.y);
            pawn.schedule.Execute(() =>
            {
                pawn.AddToClassList("en-marche");
                pawn.style.translate = new Translate(0, 0);
            }).ExecuteLater(Start);
        }
    }
}
