using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed record GameUpdate(
        Refusal Refusal,
        int FirstFactNumber,
        IReadOnlyList<Fact> Facts,
        GameState State,
        bool IsSaved);
}
