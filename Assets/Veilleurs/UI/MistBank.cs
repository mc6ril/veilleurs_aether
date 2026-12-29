using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Veilleurs.Adapters;

namespace Veilleurs.UI
{
    internal sealed class MistBank
    {
        private const int Pictures = 3;
        private const float Flattening = 0.72f;
        private const float Spread = 0.3f;
        private const float DriftDistance = 8;
        private const float DriftSpeed = 0.4f;
        private const float PartingDistance = 130;
        private const float PartingDuration = 1.8f;

        private readonly List<(VisualElement Puff, Vector2 Direction, float Phase)> _puffs = new List<(VisualElement, Vector2, float)>();
        private float? _partedAt;

        public MistBank(RegionView region)
        {
            Root.name = "brume-" + region.Id;
            Root.pickingMode = PickingMode.Ignore;
            Root.style.left = Length.Percent(region.X);
            Root.style.top = Length.Percent(region.Y);
            System.Random random = new System.Random(region.Id.Sum(letter => letter));
            int count = region.IsPlace ? 7 : 4;
            float size = region.IsPlace ? 205 : 108;
            for (int index = 0; index < count; index++)
            {
                AddPuff(random, index, 2 * Mathf.PI * index / count, size);
            }
        }

        public VisualElement Root { get; } = Build.Box("brume");

        public void Part(float now)
        {
            _partedAt ??= now;
        }

        public bool IsGone(float now)
        {
            return now - _partedAt > PartingDuration;
        }

        public void Drift(float now)
        {
            float parting = _partedAt == null ? 0 : Mathf.Clamp01((now - _partedAt.Value) / PartingDuration);
            Root.style.opacity = 1 - parting;
            foreach ((VisualElement puff, Vector2 direction, float phase) in _puffs)
            {
                float swing = Mathf.Sin((now * DriftSpeed) + phase);
                Vector2 offset = (direction * PartingDistance * parting) + new Vector2(swing * DriftDistance, swing * DriftDistance / 3);
                puff.style.translate = new Translate(offset.x, offset.y);
            }
        }

        private void AddPuff(System.Random random, int index, float baseAngle, float size)
        {
            bool isCenter = index == 0;
            float angle = baseAngle + (float)random.NextDouble();
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float width = isCenter ? size * 1.1f : size * (0.75f + (0.25f * (float)random.NextDouble()));
            Vector2 center = isCenter ? Vector2.zero : new Vector2(direction.x, direction.y * 0.6f) * size * Spread;
            VisualElement puff = Build.Box("brume-nuage");
            puff.AddToClassList("brume-" + random.Next(1, Pictures + 1));
            puff.pickingMode = PickingMode.Ignore;
            puff.style.width = width;
            puff.style.height = width * Flattening;
            puff.style.left = center.x - (width / 2);
            puff.style.top = center.y - (width * Flattening / 2);
            puff.style.rotate = new Rotate(random.Next(-18, 19));
            Root.Add(puff);
            _puffs.Add((puff, direction, (float)random.NextDouble() * 2 * Mathf.PI));
        }
    }
}
