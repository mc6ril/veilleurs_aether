using System;
using System.Collections.Generic;
using System.Linq;

// C# PUR : combat de groupe avec portee (melee/distance), retrait
// individuel et partage equitable des degats. Testable sans Unity.
//
// Regle :
//  - chaque heros ACTIF (non a terre, non retire) lance ses des,
//    on retient son meilleur, et on ADDITIONNE ces meilleurs des.
//  - on compare ce total au meilleur de de la creature.
//  - heros gagnent : la creature encaisse le total.
//  - heros perdent : les degats vont aux heros AU CONTACT actifs,
//    repartis equitablement, le PLUS ROBUSTE prenant le surplus impair.
//    S'il n'y a plus aucun heros au contact actif, les heros A DISTANCE
//    encaissent a leur tour (meme repartition).
//  - egalite : la creature encaisse ET les heros encaissent.
//  - un heros a distance contribue a l'attaque meme s'il est protege.
//  - un heros peut se retirer entre deux rounds (gratuit) : il ne
//    participe plus au combat mais reste en jeu.

public enum CombatRange { Melee, Ranged }

// L'aptitude distinctive de chaque Veilleur (voir HeroData.ability).
// Chacune modifie une seule regle de combat, de facon deterministe et
// testable sans Unity.
public enum HeroAbility
{
    None,
    WarriorShield,  // La Lame       : encaisse 1 degat de moins (plancher 0)
    ArcherReroll,   // L'Archere     : un de a 1 est aussitot relance
    MageFlip,       // Le Tisseur    : un de a 1 devient un succes maximal
    DwarfFloor      // Le Forgeron   : un de ne descend jamais sous la moitie du max
}

// Interface minimale pour tout ce qui peut encaisser des degats.
// Permet a CombatMath.Distribute de rester agnostique du type concret
// (CombatHero, dans CombatController).
public interface IDamageable
{
    string Name { get; }
    int Willpower { get; set; }
    HeroAbility Ability { get; }
}

// Utilitaires de combat partages : une seule implementation des regles
// de des et de repartition des degats, utilisee partout.
public static class CombatMath
{
    // Lance N des et renvoie le meilleur, en appliquant l'aptitude du
    // heros a chaque de individuellement. 'rolls', si fourni, recoit la
    // valeur effective (post-aptitude) de chaque de lance -- pour pouvoir
    // l'afficher dans le journal de combat.
    public static int BestOf(IDiceRoller dice, int numDice, int dieMax, HeroAbility ability = HeroAbility.None, List<int> rolls = null)
    {
        int best = 0;
        for (int i = 0; i < numDice; i++)
        {
            int r = ApplyAbilityToRoll(dice.Roll(dieMax), dieMax, dice, ability);
            rolls?.Add(r);
            best = Math.Max(best, r);
        }
        return best;
    }

    // Une seule regle par aptitude, appliquee au moment du jet.
    private static int ApplyAbilityToRoll(int roll, int dieMax, IDiceRoller dice, HeroAbility ability)
    {
        switch (ability)
        {
            case HeroAbility.MageFlip:
                return roll == 1 ? dieMax : roll;
            case HeroAbility.ArcherReroll:
                return roll == 1 ? dice.Roll(dieMax) : roll;
            case HeroAbility.DwarfFloor:
                int floor = (dieMax + 1) / 2;
                return Math.Max(roll, floor);
            default:
                return roll;
        }
    }

    // Repartit 'total' degats equitablement entre les cibles.
    // Le surplus impair va aux plus robustes (protege les faibles).
    // WarriorShield reduit d'1 les degats individuels encaisses (plancher 0).
    public static List<string> Distribute<T>(List<T> targets, int total) where T : IDamageable
    {
        var hit = new List<string>();
        if (targets == null || targets.Count == 0 || total <= 0) return hit;

        int baseDmg = total / targets.Count;
        int remainder = total - baseDmg * targets.Count;

        foreach (var t in targets.OrderByDescending(x => x.Willpower).ToList())
        {
            int dmg = baseDmg;
            if (remainder > 0) { dmg += 1; remainder--; }
            if (t.Ability == HeroAbility.WarriorShield) dmg = Math.Max(0, dmg - 1);
            if (dmg > 0)
            {
                t.Willpower -= dmg;
                hit.Add(t.Name);
            }
        }
        return hit;
    }
}

public interface IDiceRoller
{
    int Roll(int sides); // 1..sides
}

public class SystemDiceRoller : IDiceRoller
{
    private Random rng;
    public SystemDiceRoller(int? seed = null)
    {
        rng = seed.HasValue ? new Random(seed.Value) : new Random();
    }
    public int Roll(int sides) => rng.Next(1, sides + 1);
}