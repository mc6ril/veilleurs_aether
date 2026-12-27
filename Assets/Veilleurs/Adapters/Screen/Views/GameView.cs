using System.Collections.Generic;

namespace Veilleurs.Adapters
{
    public sealed record GameView(
        string Title,
        int Day,
        int Rust,
        int RustLimit,
        string Objective,
        string RegionDetails,
        string Notice,
        string Prompt,
        GameEnd End,
        string EndText,
        StoryView Story,
        FightView Fight,
        IReadOnlyList<RegionView> Regions,
        IReadOnlyList<LinkView> Links,
        IReadOnlyList<HeroView> Heroes,
        IReadOnlyList<CommandView> Commands,
        IReadOnlyList<string> Journal);
}
