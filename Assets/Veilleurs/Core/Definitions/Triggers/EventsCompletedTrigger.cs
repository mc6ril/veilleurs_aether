using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed record EventsCompletedTrigger(IReadOnlyList<string> EventIds) : Trigger;
}
