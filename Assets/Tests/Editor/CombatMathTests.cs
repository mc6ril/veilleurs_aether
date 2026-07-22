using System.Collections.Generic;
using NUnit.Framework;

public class CombatMathTests
{
    // Renvoie les valeurs de la file dans l'ordre, puis se repete sur la derniere.
    private class ScriptedDiceRoller : IDiceRoller
    {
        private readonly Queue<int> rolls;
        public ScriptedDiceRoller(params int[] values) => rolls = new Queue<int>(values);
        public int Roll(int sides) => rolls.Count > 1 ? rolls.Dequeue() : rolls.Peek();
    }

    private class TestTarget : IDamageable
    {
        public string Name { get; set; }
        public int Willpower { get; set; }
        public HeroAbility Ability { get; set; }
    }

    [Test]
    public void BestOf_KeepsHighestRoll()
    {
        var dice = new ScriptedDiceRoller(2, 5, 3);

        int best = CombatMath.BestOf(dice, numDice: 3, dieMax: 6);

        Assert.AreEqual(5, best);
    }

    [Test]
    public void BestOf_MageFlip_TurnsOneIntoMaxRoll()
    {
        var dice = new ScriptedDiceRoller(1);

        int best = CombatMath.BestOf(dice, numDice: 1, dieMax: 6, HeroAbility.MageFlip);

        Assert.AreEqual(6, best);
    }

    [Test]
    public void Distribute_SplitsDamageEquallyAndGivesRemainderToStrongest()
    {
        var weak = new TestTarget { Name = "weak", Willpower = 1 };
        var strong = new TestTarget { Name = "strong", Willpower = 5 };
        var targets = new List<TestTarget> { weak, strong };

        CombatMath.Distribute(targets, total: 5);

        // base = 2 chacun, reste 1 va au plus robuste (strong)
        Assert.AreEqual(-1, weak.Willpower);
        Assert.AreEqual(2, strong.Willpower);
    }

    [Test]
    public void Distribute_WarriorShieldReducesDamageWithFloorZero()
    {
        var shielded = new TestTarget { Name = "shielded", Willpower = 3, Ability = HeroAbility.WarriorShield };
        var targets = new List<TestTarget> { shielded };

        CombatMath.Distribute(targets, total: 1);

        // 1 degat - 1 (bouclier) = 0, plancher a 0 -> pas touche
        Assert.AreEqual(3, shielded.Willpower);
    }

    [Test]
    public void Distribute_WithNoTargetsOrNoDamage_DoesNothing()
    {
        var targets = new List<TestTarget>();

        List<string> hitEmpty = CombatMath.Distribute(targets, total: 5);
        Assert.IsEmpty(hitEmpty);

        var alive = new TestTarget { Name = "alive", Willpower = 3 };
        List<string> hitZero = CombatMath.Distribute(new List<TestTarget> { alive }, total: 0);
        Assert.IsEmpty(hitZero);
        Assert.AreEqual(3, alive.Willpower);
    }
}
