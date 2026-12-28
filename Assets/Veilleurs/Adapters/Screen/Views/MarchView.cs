using System.Collections.Generic;

namespace Veilleurs.Adapters
{
    public sealed record MarchView(string FromId, IReadOnlyList<string> Steps, int StepsTonight);
}
