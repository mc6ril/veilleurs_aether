using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    internal sealed class RewardSharing
    {
        private readonly GameContext _context;
        private readonly HeroCondition _condition;
        private readonly Purse _purse;

        public RewardSharing(GameContext context, HeroCondition condition, Purse purse)
        {
            _context = context;
            _condition = condition;
            _purse = purse;
        }

        public void Offer(int amount, IReadOnlyList<string> heroIds)
        {
            if (heroIds.Count == 1 && !_context.Chronicle.UsesGold)
            {
                Give(heroIds[0], amount);
                return;
            }

            _context.State.Reward = new RewardState { Amount = amount, HeroIds = heroIds.ToList() };
            _context.Emit(new RewardOffered(amount, heroIds.ToList()));
        }

        public Refusal Share(string heroId, IReadOnlyDictionary<string, int> shares, int gold)
        {
            RewardState reward = _context.State.Reward;
            if (reward == null || !reward.HeroIds.Contains(heroId))
            {
                return Refusal.NotAwaited;
            }

            if (shares.Values.Any(share => share < 0)
                || gold < 0
                || (gold > 0 && !_context.Chronicle.UsesGold)
                || shares.Values.Sum() + gold != reward.Amount
                || !shares.Keys.All(reward.HeroIds.Contains))
            {
                return Refusal.InvalidShare;
            }

            _context.State.Reward = null;
            foreach (string winner in reward.HeroIds.Where(id => shares.ContainsKey(id) && shares[id] > 0))
            {
                Give(winner, shares[winner]);
            }

            _purse.Change(gold);

            return Refusal.None;
        }

        private void Give(string heroId, int amount)
        {
            _context.Emit(new RewardShared(heroId, amount));
            _condition.ChangeWillpower(_context.Hero(heroId), amount);
        }
    }
}
