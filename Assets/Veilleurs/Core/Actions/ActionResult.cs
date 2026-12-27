using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed record ActionResult(Refusal Refusal, int FirstFactNumber, IReadOnlyList<Fact> Facts);
}
