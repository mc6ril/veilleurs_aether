namespace Veilleurs.Core
{
    internal sealed class Victory
    {
        private readonly GameContext _context;

        public Victory(GameContext context)
        {
            _context = context;
        }

        public void Check()
        {
            VictoryCondition condition = _context.Chronicle.Victory;
            if (condition == null || _context.IsOver)
            {
                return;
            }

            if (_context.State.Heroes.Exists(hero => hero.RegionId == condition.RegionId && hero.Items.Contains(condition.ItemId)))
            {
                _context.State.Status = GameStatus.Won;
                _context.Emit(new GameWon());
            }
        }
    }
}
