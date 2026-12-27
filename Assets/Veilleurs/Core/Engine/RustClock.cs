namespace Veilleurs.Core
{
    internal sealed class RustClock
    {
        private readonly GameContext _context;
        private readonly Story _story;

        public RustClock(GameContext context, Story story)
        {
            _context = context;
            _story = story;
        }

        public void Advance()
        {
            if (_context.IsOver)
            {
                return;
            }

            GameState state = _context.State;
            state.Rust++;
            _context.Emit(new RustAdvanced(state.Rust));
            if (state.Rust >= _context.Chronicle.RustLimit)
            {
                state.Status = GameStatus.Lost;
                _context.Emit(new GameLost());
                return;
            }

            _story.RustReached(state.Rust);
        }
    }
}
