namespace Veilleurs.Core
{
    internal sealed class Purse
    {
        private readonly GameContext _context;

        public Purse(GameContext context)
        {
            _context = context;
        }

        public Refusal Give(HeroState hero, int amount, string receiverId)
        {
            if (amount < 1 || hero.Gold < amount)
            {
                return Refusal.NotEnoughGold;
            }

            HeroState receiver = _context.State.Heroes.Find(candidate => candidate.Id == receiverId);
            Refusal refusal = Meeting.Check(hero, receiver);
            if (refusal != Refusal.None)
            {
                return refusal;
            }

            hero.Gold -= amount;
            receiver.Gold += amount;
            _context.Emit(new GoldGiven(hero.Id, receiver.Id, amount));
            return Refusal.None;
        }

        public void Change(HeroState hero, int delta)
        {
            hero.Gold += delta;
            _context.Emit(new GoldChanged(hero.Id, delta, hero.Gold));
        }
    }
}
