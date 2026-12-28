using System.Collections.Generic;

namespace Veilleurs.Adapters
{
    public sealed record GameTexts(
        string Chapter,
        string Title,
        StoryText Introduction,
        string VictoryTitle,
        string Victory,
        string Defeat,
        string CitadelLost,
        IReadOnlyDictionary<string, NamedText> Heroes,
        IReadOnlyDictionary<string, string> Creatures,
        IReadOnlyDictionary<string, string> Regions,
        IReadOnlyDictionary<string, string> Items,
        IReadOnlyDictionary<string, string> Offers,
        IReadOnlyDictionary<string, ObjectiveText> Objectives,
        IReadOnlyDictionary<string, StoryText> Events);
}
