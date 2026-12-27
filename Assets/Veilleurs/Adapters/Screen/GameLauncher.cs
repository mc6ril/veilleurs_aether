using System;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    public sealed class GameLauncher : IGameLauncher
    {
        private const string LocalPlayer = "joueur-1";

        private readonly GameData _data;
        private readonly ISaveStore _saves;
        private readonly Func<ulong> _drawSeed;

        public GameLauncher(GameData data, ISaveStore saves, Func<ulong> drawSeed)
        {
            _data = data;
            _saves = saves;
            _drawSeed = drawSeed;
        }

        public string ChronicleId => _data.Definition.Chronicle.Id;

        public string Chapter => _data.Texts.Chapter;

        public string Title => _data.Texts.Title;

        public bool CanResume
        {
            get
            {
                LoadedSave save = _saves.Load();
                return save.Kind == LoadedSaveKind.Found
                    && save.State.Status == GameStatus.InProgress
                    && save.State.ChronicleId == _data.Definition.Chronicle.Id
                    && save.State.ChronicleVersion == _data.Definition.Chronicle.Version;
            }
        }

        public IGameScreen NewGame()
        {
            return Open(Game.Create(_data.Definition, new[] { LocalPlayer }, new SeededDice(_drawSeed())), true);
        }

        public IGameScreen Resume()
        {
            GameState state = _saves.Load().State;
            return Open(Game.Restore(_data.Definition, state, new SeededDice(state.DiceState)), false);
        }

        private IGameScreen Open(Game game, bool isNewGame)
        {
            return new GameScreen(_data, new LocalTransport(new Arbiter(game, _saves), new MessageCodec()), isNewGame);
        }
    }
}
