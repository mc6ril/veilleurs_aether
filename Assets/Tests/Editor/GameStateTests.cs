using System.Collections.Generic;
using NUnit.Framework;

public class GameStateTests
{
    // citadelle(0) -- a(1) -- b(1)
    private static GameState MakeState(int rustStart = 0, int rustLossThreshold = 10)
    {
        var regions = new Dictionary<string, GameState.RegionInfo>
        {
            ["citadelle"] = new GameState.RegionInfo { entryCost = 0, neighbors = new HashSet<string> { "a" } },
            ["a"] = new GameState.RegionInfo { entryCost = 1, neighbors = new HashSet<string> { "citadelle", "b" } },
            ["b"] = new GameState.RegionInfo { entryCost = 1, neighbors = new HashSet<string> { "a" } },
        };
        return new GameState(regions, rustStart, rustLossThreshold);
    }

    [Test]
    public void SpendOneCycle_DecrementsWhileAvailable()
    {
        var hero = new HeroState("h1", "b", startingCycles: 2, willpower: 3);

        Assert.IsTrue(hero.SpendOneCycle());
        Assert.AreEqual(1, hero.cyclesRemaining);
        Assert.IsTrue(hero.SpendOneCycle());
        Assert.AreEqual(0, hero.cyclesRemaining);
        Assert.IsFalse(hero.SpendOneCycle());
        Assert.AreEqual(0, hero.cyclesRemaining);
    }

    [Test]
    public void SpendCycles_FailsAtomicallyWhenNotEnough()
    {
        var hero = new HeroState("h1", "b", startingCycles: 2, willpower: 3);

        Assert.IsFalse(hero.SpendCycles(3));
        Assert.AreEqual(2, hero.cyclesRemaining); // tout ou rien : rien depense en cas d'echec
    }

    [Test]
    public void MoveHero_SpendsCyclesAndUpdatesRegion()
    {
        var state = MakeState();
        state.AddHero(new HeroState("h1", "b", startingCycles: 6, willpower: 3));

        ActionResult result = state.MoveHero("h1", "a");

        Assert.IsTrue(result.success);
        HeroState hero = state.GetHero("h1");
        Assert.AreEqual("a", hero.currentRegionId);
        Assert.AreEqual(5, hero.cyclesRemaining);
    }

    [Test]
    public void MoveHero_FailsAndDoesNotSpendWhenNotEnoughCycles()
    {
        var state = MakeState();
        state.AddHero(new HeroState("h1", "b", startingCycles: 0, willpower: 3));

        ActionResult result = state.MoveHero("h1", "a");

        Assert.IsFalse(result.success);
        HeroState hero = state.GetHero("h1");
        Assert.AreEqual("b", hero.currentRegionId);
        Assert.AreEqual(0, hero.cyclesRemaining);
    }

    [Test]
    public void FindPath_ReturnsCheapestRouteRegionByRegion()
    {
        var state = MakeState();

        List<string> path = state.FindPath("b", "citadelle");

        CollectionAssert.AreEqual(new[] { "a", "citadelle" }, path);
    }

    [Test]
    public void AdvanceRust_ReportsDefeatOnceThresholdReached()
    {
        var state = MakeState(rustStart: 0, rustLossThreshold: 3);

        state.AdvanceRust(2);
        Assert.IsFalse(state.IsRustDefeat());

        state.AdvanceRust(1);
        Assert.IsTrue(state.IsRustDefeat());
    }
}
