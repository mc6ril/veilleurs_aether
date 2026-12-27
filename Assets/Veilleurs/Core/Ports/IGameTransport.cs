using System;

namespace Veilleurs.Core
{
    public interface IGameTransport
    {
        event Action<GameUpdate> Received;

        void Connect();

        void Send(GameAction action);
    }
}
