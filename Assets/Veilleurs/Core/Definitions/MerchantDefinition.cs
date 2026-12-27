using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed record MerchantDefinition(string RegionId, IReadOnlyList<OfferDefinition> Offers);
}
