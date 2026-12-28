using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed record ShareReward(string PlayerId, string HeroId, IReadOnlyDictionary<string, int> Willpower, IReadOnlyDictionary<string, int> Gold)
        : GameAction(PlayerId, HeroId);
}
