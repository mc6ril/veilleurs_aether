using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Veilleurs.Adapters;

namespace Veilleurs.UI
{
    internal sealed class MistLayer
    {
        private const int Frame = 50;

        private readonly Dictionary<string, MistBank> _banks = new Dictionary<string, MistBank>();

        public MistLayer()
        {
            Root.pickingMode = PickingMode.Ignore;
            Root.schedule.Execute(Drift).Every(Frame);
        }

        public VisualElement Root { get; } = Build.Box("couche");

        public void Show(GameView view)
        {
            foreach (RegionView region in view.Regions.Where(region => region.HasFog && !_banks.ContainsKey(region.Id)))
            {
                MistBank bank = new MistBank(region);
                _banks[region.Id] = bank;
                Root.Add(bank.Root);
            }

            bool isMapVisible = view.Story == null && view.Fight == null;
            foreach (RegionView region in view.Regions.Where(region => isMapVisible && !region.HasFog && _banks.ContainsKey(region.Id)))
            {
                _banks[region.Id].Part(Time.realtimeSinceStartup);
            }
        }

        private void Drift()
        {
            float now = Time.realtimeSinceStartup;
            foreach ((string regionId, MistBank bank) in _banks.Select(pair => (pair.Key, pair.Value)).ToList())
            {
                bank.Drift(now);
                if (bank.IsGone(now))
                {
                    bank.Root.RemoveFromHierarchy();
                    _banks.Remove(regionId);
                }
            }
        }
    }
}
