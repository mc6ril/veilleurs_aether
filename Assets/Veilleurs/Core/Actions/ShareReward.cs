using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed record ShareReward(string PlayerId, string HeroId, IReadOnlyDictionary<string, int> Shares, int Gold = 0)
        : GameAction(PlayerId, HeroId);
}
