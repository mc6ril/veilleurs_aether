using System;

namespace Veilleurs.Core
{
    public sealed class Arbiter
    {
        private readonly Game _game;
        private readonly ISaveStore _saves;

        public Arbiter(Game game, ISaveStore saves)
        {
            _game = game;
            _saves = saves;
        }

        public GameUpdate Current()
        {
            GameState state = _game.PublicSnapshot();
            return new GameUpdate(Refusal.None, state.NextFactNumber, Array.Empty<Fact>(), state, true);
        }

        public GameUpdate Handle(GameAction action)
        {
            ActionResult result = _game.Execute(action);
            bool isSaved = result.Refusal != Refusal.None || _saves.Save(_game.Snapshot());
            return new GameUpdate(result.Refusal, result.FirstFactNumber, result.Facts, _game.PublicSnapshot(), isSaved);
        }
    }
}
