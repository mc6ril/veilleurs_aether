using System.Collections.Generic;
using System.Linq;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    internal sealed class RewardDraft
    {
        private readonly Dictionary<string, int> _shares = new Dictionary<string, int>();

        public int Gold { get; private set; }

        public int Given => _shares.Values.Sum() + Gold;

        public int ShareOf(string heroId)
        {
            return _shares.TryGetValue(heroId, out int share) ? share : 0;
        }

        public void GivePoint(string heroId)
        {
            _shares[heroId] = ShareOf(heroId) + 1;
        }

        public void GiveGold()
        {
            Gold++;
        }

        public void ProposeEqualShare(RewardState reward)
        {
            Reset();
            for (int point = 0; point < reward.Amount; point++)
            {
                GivePoint(reward.HeroIds[point % reward.HeroIds.Count]);
            }
        }

        public void Reset()
        {
            _shares.Clear();
            Gold = 0;
        }

        public ShareReward ToAction(string playerId, string heroId)
        {
            return new ShareReward(playerId, heroId, new Dictionary<string, int>(_shares), Gold);
        }
    }
}
