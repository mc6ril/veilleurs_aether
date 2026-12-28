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

        public Refusal Share(string heroId, IReadOnlyDictionary<string, int> willpower, IReadOnlyDictionary<string, int> gold)
        {
            RewardState reward = _context.State.Reward;
            if (reward == null || !reward.HeroIds.Contains(heroId))
            {
                return Refusal.NotAwaited;
            }

            List<KeyValuePair<string, int>> parts = willpower.Concat(gold).ToList();
            if (parts.Any(part => part.Value < 0 || !reward.HeroIds.Contains(part.Key))
                || parts.Sum(part => part.Value) != reward.Amount
                || (gold.Values.Sum() > 0 && !_context.Chronicle.UsesGold))
            {
                return Refusal.InvalidShare;
            }

            _context.State.Reward = null;
            foreach (string winner in reward.HeroIds)
            {
                if (willpower.TryGetValue(winner, out int points) && points > 0)
                {
                    Give(winner, points);
                }

                if (gold.TryGetValue(winner, out int coins) && coins > 0)
                {
                    _purse.Change(_context.Hero(winner), coins);
                }
            }

            return Refusal.None;
        }

        private void Give(string heroId, int amount)
        {
            _context.Emit(new RewardShared(heroId, amount));
            _condition.ChangeWillpower(_context.Hero(heroId), amount);
        }
    }
}
