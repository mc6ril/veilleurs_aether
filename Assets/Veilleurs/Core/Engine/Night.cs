namespace Veilleurs.Core
{
    internal sealed class Night
    {
        private readonly GameContext _context;
        private readonly HeroCondition _condition;

        public Night(GameContext context, HeroCondition condition)
        {
            _context = context;
            _condition = condition;
        }

        public void Fall()
        {
            GameState state = _context.State;
            _context.Emit(new NightFell(state.Day));
            state.Day++;
            state.Heroes.ForEach(_condition.StartDay);
            _context.Emit(new DayStarted(state.Day));
        }
    }
}
