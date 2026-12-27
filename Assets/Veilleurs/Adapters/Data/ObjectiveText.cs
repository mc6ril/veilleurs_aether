using System.Collections.Generic;

namespace Veilleurs.Adapters
{
    public sealed record ObjectiveText(string Name, string Description, IReadOnlyList<string> Regions);
}
