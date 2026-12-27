using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed record EventDefinition(string Id, Trigger Trigger, IReadOnlyList<Effect> Effects);
}
