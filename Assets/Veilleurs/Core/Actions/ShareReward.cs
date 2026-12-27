using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed record ShareReward(string PlayerId, string HeroId, IReadOnlyDictionary<string, int> Shares)
        : GameAction(PlayerId, HeroId);
}
