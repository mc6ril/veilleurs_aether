using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    internal sealed record SaveFile(int Format, GameState State)
    {
        public const int CurrentFormat = 1;
    }
}
