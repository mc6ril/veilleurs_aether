using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed record OfferDefinition(string Id, int Price, IReadOnlyList<Effect> Effects);
}
