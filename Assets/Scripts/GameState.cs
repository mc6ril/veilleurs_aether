using System;
using System.Collections.Generic;

// C# PUR : aucune dependance a UnityEngine.
// Tient l'etat d'une partie et expose des actions qui le modifient.
// Analogie React : c'est ton reducer + son state.

// --- L'etat d'un heros pendant la partie ---
public class HeroState
{
    public string heroId;
    public string currentRegionId;
    public int cyclesRemaining;
    public int willpower;

    // Les "heures de la nuit" facon Andor : quand les Cycles normaux sont
    // epuises, le heros peut puiser dans 3 Cycles bonus, chacun coutant
    // 1 point de volonte.
    public int bonusCyclesLeft;
    public const int MaxBonusCycles = 3;

    // Inventaire individuel : chaque heros porte ses propres objets
    public List<string> inventory = new List<string>();

    public HeroState(string heroId, string startRegionId, int startingCycles, int willpower)
    {
        this.heroId = heroId;
        this.currentRegionId = startRegionId;
        this.cyclesRemaining = startingCycles;
        this.willpower = willpower;
        this.bonusCyclesLeft = MaxBonusCycles;
    }

    public bool IsDown => willpower <= 0;

    // Cascade de depense d'UN Cycle, reutilisable par le deplacement ET le combat :
    //  - Cycle normal si dispo (volonte inchangee)
    //  - sinon Cycle bonus (-1 volonte)
    //  - sinon echec (bloque)
    public bool SpendOneCycle()
    {
        if (cyclesRemaining > 0)
        {
            cyclesRemaining--;
            return true;
        }
        if (bonusCyclesLeft > 0)
        {
            bonusCyclesLeft--;
            willpower--;              // chaque Cycle bonus coute 1 volonte
            return true;
        }
        return false;                // plus rien a depenser
    }

    // Peut-il encore depenser au moins un Cycle (normal ou bonus) ?
    public bool CanSpendCycle => cyclesRemaining > 0 || bonusCyclesLeft > 0;

    // Depenser plusieurs Cycles d'un coup (ex: cout d'entree d'une region).
    // Renvoie true seulement si TOUT a pu etre paye.
    public bool SpendCycles(int amount)
    {
        for (int i = 0; i < amount; i++)
        {
            if (!SpendOneCycle()) return false;
        }
        return true;
    }
}

// --- Resultat d'une action ---
public class ActionResult
{
    public bool success;
    public string message;

    public static ActionResult Ok(string msg = "") => new ActionResult { success = true, message = msg };
    public static ActionResult Fail(string msg) => new ActionResult { success = false, message = msg };
}

// --- L'etat global de la partie ---
public class GameState
{
    public List<HeroState> heroes = new List<HeroState>();
    public int rustLevel;
    public int rustLossThreshold;

    private Dictionary<string, RegionInfo> regions;

    public class RegionInfo
    {
        public int entryCost;
        public HashSet<string> neighbors;
    }

    public GameState(Dictionary<string, RegionInfo> regions, int rustStart, int rustLossThreshold)
    {
        this.regions = regions;
        this.rustLevel = rustStart;
        this.rustLossThreshold = rustLossThreshold;
    }

    public void AddHero(HeroState hero) => heroes.Add(hero);

    // Expose l'adjacence (lecture seule) pour le TurnController :
    // il en a besoin pour calculer les distances vers la Citadelle.
    public Dictionary<string, HashSet<string>> GetAdjacency()
    {
        var adj = new Dictionary<string, HashSet<string>>();
        foreach (var kv in regions)
            adj[kv.Key] = kv.Value.neighbors;
        return adj;
    }

    public HeroState GetHero(string heroId) => heroes.Find(h => h.heroId == heroId);

    // Dijkstra depuis 'fromRegionId' : le cout d'un chemin est la somme des
    // couts d'entree des regions traversees (le cout depend de la region
    // qu'on rejoint, pas de celle qu'on quitte -- meme regle que MoveHero).
    private Dictionary<string, int> DijkstraFrom(string fromRegionId, out Dictionary<string, string> prev)
    {
        prev = new Dictionary<string, string>();
        var dist = new Dictionary<string, int>();
        if (!regions.ContainsKey(fromRegionId)) return dist;

        dist[fromRegionId] = 0;
        var visited = new HashSet<string>();
        var frontier = new SortedSet<(int cost, string id)>(
            Comparer<(int cost, string id)>.Create((a, b) =>
                a.cost != b.cost ? a.cost.CompareTo(b.cost) : string.CompareOrdinal(a.id, b.id)));
        frontier.Add((0, fromRegionId));

        while (frontier.Count > 0)
        {
            var (d, u) = frontier.Min;
            frontier.Remove(frontier.Min);
            if (!visited.Add(u)) continue;
            if (!regions.ContainsKey(u)) continue;

            foreach (string n in regions[u].neighbors)
            {
                if (!regions.ContainsKey(n)) continue;
                int cand = d + regions[n].entryCost;
                if (!dist.TryGetValue(n, out int cur) || cand < cur)
                {
                    dist[n] = cand;
                    prev[n] = u;
                    frontier.Add((cand, n));
                }
            }
        }

        return dist;
    }

    // Chemin le moins cher (en Cycles) vers 'targetRegionId', region par
    // region. Renvoie une liste vide si deja sur place, null si inaccessible.
    public List<string> FindPath(string fromRegionId, string targetRegionId)
    {
        if (fromRegionId == targetRegionId) return new List<string>();

        var dist = DijkstraFrom(fromRegionId, out var prev);
        if (!dist.ContainsKey(targetRegionId)) return null;

        var path = new List<string>();
        string node = targetRegionId;
        while (node != fromRegionId)
        {
            path.Add(node);
            if (!prev.TryGetValue(node, out node)) return null;
        }
        path.Reverse();
        return path;
    }

    // Toutes les regions atteignables depuis 'fromRegionId' pour un budget
    // de Cycles donne (inclut la region de depart).
    public HashSet<string> ReachableWithinBudget(string fromRegionId, int budget)
    {
        var result = new HashSet<string> { fromRegionId };
        foreach (var kv in DijkstraFrom(fromRegionId, out _))
            if (kv.Value <= budget) result.Add(kv.Key);
        return result;
    }

    // --- ACTION : deplacer un heros vers une region voisine ---
    public ActionResult MoveHero(string heroId, string targetRegionId)
    {
        HeroState hero = GetHero(heroId);
        if (hero == null) return ActionResult.Fail($"Heros '{heroId}' introuvable.");

        if (!regions.ContainsKey(hero.currentRegionId))
            return ActionResult.Fail($"Region courante '{hero.currentRegionId}' inconnue.");

        if (!regions.ContainsKey(targetRegionId))
            return ActionResult.Fail($"Region cible '{targetRegionId}' inconnue.");

        RegionInfo current = regions[hero.currentRegionId];
        if (!current.neighbors.Contains(targetRegionId))
            return ActionResult.Fail($"'{targetRegionId}' n'est pas adjacente a '{hero.currentRegionId}'.");

        int cost = regions[targetRegionId].entryCost;

        // Verifier qu'il peut payer AVANT de bouger (sans le mettre a moitie
        // dans un etat incoherent). On simule le cout total disponible.
        if (!HasEnoughCycles(hero, cost))
            return ActionResult.Fail($"Pas assez de Cycles pour entrer (cout {cost}).");

        hero.SpendCycles(cost);
        hero.currentRegionId = targetRegionId;
        return ActionResult.Ok($"{heroId} entre dans {targetRegionId} (-{cost}, cycles {hero.cyclesRemaining}, bonus {hero.bonusCyclesLeft}, volonte {hero.willpower}).");
    }

    // Verifie qu'un heros peut payer 'amount' Cycles au total (normaux + bonus).
    private bool HasEnoughCycles(HeroState hero, int amount)
    {
        return hero.cyclesRemaining + hero.bonusCyclesLeft >= amount;
    }

    // --- ACTION : faire progresser la Rouille ---
    public ActionResult AdvanceRust(int amount)
    {
        rustLevel += amount;
        if (rustLevel >= rustLossThreshold)
            return ActionResult.Ok($"Rouille a {rustLevel}. La Citadelle est atteinte -- DEFAITE.");
        return ActionResult.Ok($"Rouille a {rustLevel}/{rustLossThreshold}.");
    }

    public bool IsRustDefeat() => rustLevel >= rustLossThreshold;
}