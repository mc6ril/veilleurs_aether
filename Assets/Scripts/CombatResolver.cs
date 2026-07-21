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


// Interface minimale pour tout ce qui peut encaisser des degats.
// Permet de partager la logique de repartition entre Combatant
// (CombatResolver) et CombatHero (CombatController).
public interface IDamageable
{
    string Name { get; }
    int Willpower { get; set; }
}

// Utilitaires de combat partages : une seule implementation des regles
// de des et de repartition des degats, utilisee partout.
public static class CombatMath
{
    // Lance N des et renvoie le meilleur.
    public static int BestOf(IDiceRoller dice, int numDice, int dieMax)
    {
        int best = 0;
        for (int i = 0; i < numDice; i++)
            best = Math.Max(best, dice.Roll(dieMax));
        return best;
    }

    // Repartit 'total' degats equitablement entre les cibles.
    // Le surplus impair va aux plus robustes (protege les faibles).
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

public class Combatant : IDamageable
{
    public string Name => name;
    public int Willpower { get => willpower; set => willpower = value; }

    public string name;
    public int numDice;
    public int dieMax;
    public int willpower;
    public CombatRange range;
    public bool retired;          // s'est retire du combat en cours

    public Combatant(string name, int numDice, int dieMax, int willpower, CombatRange range)
    {
        this.name = name;
        this.numDice = numDice;
        this.dieMax = dieMax;
        this.willpower = willpower;
        this.range = range;
        this.retired = false;
    }

    public bool IsDown => willpower <= 0;
    public bool IsActive => !IsDown && !retired;   // participe au combat ?
}

public class RoundLog
{
    public int heroTotal;
    public int enemyBestDie;
    public int enemyDamageTaken;
    public List<string> heroesHit = new List<string>();
    public string summary;
}

public enum CombatOutcome { HeroesWin, HeroesDefeated, BothDown }

public class CombatResult
{
    public CombatOutcome outcome;
    public List<RoundLog> rounds = new List<RoundLog>();
}

public static class CombatResolver
{
    // Delegue aux utilitaires partages
    public static int BestOf(IDiceRoller dice, int numDice, int dieMax)
        => CombatMath.BestOf(dice, numDice, dieMax);

    // Repartit "total" degats entre les cibles, equitablement.
    // Le surplus impair va aux plus robustes (plus haute volonte).
    public static List<string> DistributeDamage(List<Combatant> targets, int total)
        => CombatMath.Distribute(targets, total);


    // Choisit qui encaisse : les melee actifs, sinon les distants actifs.
    private static List<Combatant> PickReceivers(List<Combatant> active)
    {
        var melee = active.Where(h => h.range == CombatRange.Melee).ToList();
        if (melee.Count > 0) return melee;
        return active.Where(h => h.range == CombatRange.Ranged).ToList();
    }

    // Joue UN round. Modifie les volontes.
    public static RoundLog ResolveGroupRound(List<Combatant> heroes, Combatant enemy, IDiceRoller dice)
    {
        var active = heroes.Where(h => h.IsActive).ToList();

        int heroTotal = 0;
        foreach (var h in active)
            heroTotal += BestOf(dice, h.numDice, h.dieMax);

        int enemyBest = BestOf(dice, enemy.numDice, enemy.dieMax);

        var log = new RoundLog { heroTotal = heroTotal, enemyBestDie = enemyBest };

        if (heroTotal > enemyBest)
        {
            enemy.willpower -= heroTotal;
            log.enemyDamageTaken = heroTotal;
            log.summary = $"Heros {heroTotal} vs creature {enemyBest} -> creature -{heroTotal} " +
                          $"(reste {Math.Max(0, enemy.willpower)})";
        }
        else if (enemyBest > heroTotal)
        {
            var receivers = PickReceivers(active);
            log.heroesHit = DistributeDamage(receivers, enemyBest);
            log.summary = $"Heros {heroTotal} vs creature {enemyBest} -> " +
                          $"{string.Join("+", log.heroesHit)} encaissent {enemyBest}";
        }
        else // egalite
        {
            enemy.willpower -= heroTotal;
            log.enemyDamageTaken = heroTotal;
            var receivers = PickReceivers(active);
            log.heroesHit = DistributeDamage(receivers, enemyBest);
            log.summary = $"EGALITE {heroTotal} -> creature -{heroTotal}, " +
                          $"{string.Join("+", log.heroesHit)} encaissent {enemyBest}";
        }

        return log;
    }

    // Combat complet. Note : le retrait des heros est gere a l'exterieur
    // (entre les rounds) via le flag Combatant.retired, car c'est une
    // decision de joueur. Ici on resout tant qu'un combat est possible.
    public static CombatResult ResolveGroupCombat(
        List<Combatant> heroes, Combatant enemy, IDiceRoller dice, int maxRounds = 50)
    {
        var result = new CombatResult();

        for (int round = 0; round < maxRounds; round++)
        {
            bool anyActive = heroes.Any(h => h.IsActive);
            if (enemy.IsDown || !anyActive) break;

            result.rounds.Add(ResolveGroupRound(heroes, enemy, dice));
        }

        // Issue : on regarde qui est a terre. Un heros retire mais vivant
        // n'est pas "defait" -> le groupe n'est defait que si aucun heros
        // n'est encore debout (vivant), retire ou non.
        bool anyHeroAlive = heroes.Any(h => !h.IsDown);
        if (enemy.IsDown && !anyHeroAlive) result.outcome = CombatOutcome.BothDown;
        else if (!anyHeroAlive) result.outcome = CombatOutcome.HeroesDefeated;
        else result.outcome = CombatOutcome.HeroesWin;

        return result;
    }
}