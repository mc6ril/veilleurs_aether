namespace Veilleurs.Core
{
    internal sealed class Purse
    {
        private readonly GameContext _context;

        public Purse(GameContext context)
        {
            _context = context;
        }

        public bool CanPay(int price)
        {
            return _context.State.Gold >= price;
        }

        public void Change(int delta)
        {
            if (delta == 0)
            {
                return;
            }

            _context.State.Gold += delta;
            _context.Emit(new GoldChanged(delta, _context.State.Gold));
        }
    }
}
