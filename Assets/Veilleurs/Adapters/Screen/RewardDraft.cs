using System.Collections.Generic;
using System.Linq;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    internal sealed class RewardDraft
    {
        private readonly Dictionary<string, int> _willpower = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _gold = new Dictionary<string, int>();

        public int Given => _willpower.Values.Sum() + _gold.Values.Sum();

        public int WillpowerOf(string heroId)
        {
            return _willpower.TryGetValue(heroId, out int points) ? points : 0;
        }

        public int GoldOf(string heroId)
        {
            return _gold.TryGetValue(heroId, out int coins) ? coins : 0;
        }

        public void GiveWillpower(string heroId)
        {
            _willpower[heroId] = WillpowerOf(heroId) + 1;
        }

        public void GiveGold(string heroId)
        {
            _gold[heroId] = GoldOf(heroId) + 1;
        }

        public void SpreadWillpower(RewardState reward)
        {
            while (Given < reward.Amount)
            {
                GiveWillpower(reward.HeroIds.OrderBy(WillpowerOf).First());
            }
        }

        public void SpreadGold(RewardState reward)
        {
            while (Given < reward.Amount)
            {
                GiveGold(reward.HeroIds.OrderBy(GoldOf).First());
            }
        }

        public void Reset()
        {
            _willpower.Clear();
            _gold.Clear();
        }

        public ShareReward ToAction(string playerId, string heroId)
        {
            return new ShareReward(playerId, heroId, new Dictionary<string, int>(_willpower), new Dictionary<string, int>(_gold));
        }
    }
}
