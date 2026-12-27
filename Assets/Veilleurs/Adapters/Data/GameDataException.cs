using System;

namespace Veilleurs.Adapters
{
    public sealed class GameDataException : Exception
    {
        public GameDataException(string path, Exception cause)
            : base("Données illisibles : " + path + " — " + cause.Message, cause)
        {
        }
    }
}
