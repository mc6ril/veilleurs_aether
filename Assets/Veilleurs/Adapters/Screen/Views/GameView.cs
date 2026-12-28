using System.Collections.Generic;

namespace Veilleurs.Adapters
{
    public sealed record GameView(
        string ChronicleId,
        string Title,
        int Day,
        int Rust,
        int RustLimit,
        IReadOnlyList<int> RustEvents,
        bool UsesGold,
        int CyclesPerDay,
        int OvertimePerDay,
        int OvertimeWillpowerCost,
        int FullDiceWillpower,
        ObjectiveView Objective,
        string Notice,
        string Prompt,
        GameEnd End,
        string EndTitle,
        string EndText,
        StoryView Story,
        FightView Fight,
        IReadOnlyList<RegionView> Regions,
        IReadOnlyList<LinkView> Links,
        IReadOnlyList<MarchView> Marches,
        IReadOnlyList<EffectView> Effects,
        IReadOnlyList<HeroView> Heroes,
        IReadOnlyList<CommandView> Commands,
        IReadOnlyList<string> Journal);
}
