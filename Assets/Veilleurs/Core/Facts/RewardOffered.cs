using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed record RewardOffered(int Amount, IReadOnlyList<string> HeroIds) : Fact;
}
