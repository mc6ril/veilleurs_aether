using System.Collections.Generic;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    public sealed record GameData(GameDefinition Definition, IReadOnlyList<RegionLayout> Layout, GameTexts Texts);
}
