using System.Collections.Generic;
using NUnit.Framework;

public class TurnControllerTests
{
    // citadelle(0) -- a(1) -- b(1)
    //                 a(1) -- c(2)
    private static TurnController MakeController(int cyclesPerDay = 6, int rustLossThreshold = 10)
    {
        var regions = new Dictionary<string, GameState.RegionInfo>
        {
            ["citadelle"] = new GameState.RegionInfo { entryCost = 0, neighbors = new HashSet<string> { "a" } },
            ["a"] = new GameState.RegionInfo { entryCost = 1, neighbors = new HashSet<string> { "citadelle", "b", "c" } },
            ["b"] = new GameState.RegionInfo { entryCost = 1, neighbors = new HashSet<string> { "a" } },
            ["c"] = new GameState.RegionInfo { entryCost = 2, neighbors = new HashSet<string> { "a" } },
        };
        var state = new GameState(regions, rustStart: 0, rustLossThreshold);
        var tc = new TurnController(state, state.GetAdjacency(), citadelleId: "citadelle");
        tc.cyclesPerDay = cyclesPerDay;
        return tc;
    }

    [Test]
    public void CheckNightFalls_TransitionsToNightWhenNoHeroCanAct()
    {
        TurnController tc = MakeController(cyclesPerDay: 1);
        tc.state.AddHero(new HeroState("h1", "b", startingCycles: 1, willpower: 3));

        Assert.AreEqual(GamePhase.Day, tc.phase);

        tc.PassHero("h1");

        Assert.AreEqual(GamePhase.Night, tc.phase);
    }

    [Test]
    public void RunNight_RechargesCyclesAndAdvancesDay()
    {
        TurnController tc = MakeController(cyclesPerDay: 6);
        tc.state.AddHero(new HeroState("h1", "b", startingCycles: 0, willpower: 3));
        tc.phase = GamePhase.Night;

        tc.RunNight();

        Assert.AreEqual(GamePhase.Day, tc.phase);
        Assert.AreEqual(2, tc.day);
        Assert.AreEqual(6, tc.state.GetHero("h1").cyclesRemaining);
    }

    [Test]
    public void RunNight_TriggersGameOverWhenAllHeroesAreDown()
    {
        TurnController tc = MakeController();
        tc.state.AddHero(new HeroState("down", "b", startingCycles: 6, willpower: 0));
        tc.phase = GamePhase.Night;

        tc.RunNight();

        Assert.AreEqual(GamePhase.GameOver, tc.phase);
        Assert.AreEqual(GameEndReason.AllHeroesDown, tc.endReason);
    }

    [Test]
    public void RunNight_TriggersGameOverWhenRustReachesThreshold()
    {
        TurnController tc = MakeController(rustLossThreshold: 1);
        tc.state.AddHero(new HeroState("h1", "b", startingCycles: 6, willpower: 3));
        tc.rustPerNight = 1;
        tc.phase = GamePhase.Night;

        tc.RunNight();

        Assert.AreEqual(GamePhase.GameOver, tc.phase);
        Assert.AreEqual(GameEndReason.RustMax, tc.endReason);
    }

    [Test]
    public void MoveHeroTowards_StopsAtLastAffordableRegion()
    {
        // b -> a coute 1 (payable), a -> c coute 2 (pas payable avec 1 seul Cycle) :
        // le heros doit s'arreter a "a" sans atteindre la cible "c".
        TurnController tc = MakeController(cyclesPerDay: 1);
        tc.state.AddHero(new HeroState("h1", "b", startingCycles: 1, willpower: 3));

        ActionResult result = tc.MoveHeroTowards("h1", "c");

        Assert.IsTrue(result.success);
        Assert.AreEqual("a", tc.state.GetHero("h1").currentRegionId);
        Assert.AreEqual(0, tc.state.GetHero("h1").cyclesRemaining);
    }
}
