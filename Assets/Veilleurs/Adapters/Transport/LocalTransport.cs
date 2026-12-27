using System;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    public sealed class LocalTransport : IGameTransport
    {
        private readonly Arbiter _arbiter;
        private readonly MessageCodec _codec;

        public LocalTransport(Arbiter arbiter, MessageCodec codec)
        {
            _arbiter = arbiter;
            _codec = codec;
        }

        public event Action<GameUpdate> Received;

        public void Connect()
        {
            Deliver(_arbiter.Current());
        }

        public void Send(GameAction action)
        {
            Deliver(_arbiter.Handle(_codec.DecodeAction(_codec.Encode(action))));
        }

        private void Deliver(GameUpdate update)
        {
            Received?.Invoke(_codec.DecodeUpdate(_codec.Encode(update)));
        }
    }
}
