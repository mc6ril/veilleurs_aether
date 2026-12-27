using System;

namespace Veilleurs.Adapters
{
    internal sealed record Command(string Id, string Label, Action Run, bool IsEnabled = true);
}
