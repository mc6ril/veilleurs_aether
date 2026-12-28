namespace Veilleurs.Core
{
    internal sealed class Night
    {
        private readonly GameContext _context;
        private readonly HeroCondition _condition;
        private readonly CreatureMarch _march;
        private readonly RustClock _rust;
        private readonly WellDrinking _wells;
        private readonly Breaches _breaches;
        private readonly Companions _companions;

        public Night(GameContext context, HeroCondition condition, CreatureMarch march, RustClock rust, WellDrinking wells, Breaches breaches, Companions companions)
        {
            _context = context;
            _condition = condition;
            _march = march;
            _rust = rust;
            _wells = wells;
            _breaches = breaches;
            _companions = companions;
        }

        public void Fall()
        {
            GameState state = _context.State;
            _context.Emit(new NightFell(state.Day));
            _march.Advance();
            if (_context.IsOver)
            {
                return;
            }

            _breaches.Erupt();
            _companions.Flee();
            _rust.Advance();
            if (_context.IsOver)
            {
                return;
            }

            state.Day++;
            state.Heroes.ForEach(_condition.StartDay);
            _wells.Refill();
            _context.Emit(new DayStarted(state.Day));
            _breaches.Rumble();
        }
    }
}
