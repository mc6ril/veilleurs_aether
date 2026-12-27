using System.Collections.Generic;

namespace Veilleurs.Adapters
{
    public sealed record GameTexts(
        string Title,
        string Introduction,
        string Victory,
        string Defeat,
        IReadOnlyDictionary<string, NamedText> Heroes,
        IReadOnlyDictionary<string, string> Creatures,
        IReadOnlyDictionary<string, string> Regions,
        IReadOnlyDictionary<string, string> Items,
        IReadOnlyDictionary<string, string> Objectives,
        IReadOnlyDictionary<string, NamedText> Events);
}
