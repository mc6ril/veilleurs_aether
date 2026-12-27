using System;

namespace Veilleurs.Adapters
{
    public interface IGameScreen
    {
        event Action Changed;

        GameView View { get; }

        void SelectHero(string heroId);

        void SelectRegion(string regionId);

        void Press(string commandId);
    }
}
