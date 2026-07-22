using System.Collections.Generic;
using System.Linq;

// LE JOUR : ordre libre. N'importe quel heros peut se deplacer, attaquer
//   ou passer. Chaque action consomme des Cycles.
// LA NUIT : tombe quand plus aucun heros ne peut ou ne veut agir. Elle
//   enchaine automatiquement : deplacement des creatures deja presentes
//   (ordre croissant de moveOrder, saut des cases occupees, +N Rouille et
//   disparition si elles atteignent la Citadelle), puis Rouille +N (une
//   creature qui apparait a ce moment n'agira qu'a la nuit suivante),
//   verification de defaite, puis rechargement des Cycles.
internal class DayNightCycle
{
    private readonly TurnController tc;

    private Dictionary<string, int> distanceToCitadelle;
    private readonly Dictionary<string, HashSet<string>> adjacency;
    private readonly string citadelleId;

    // Heros ayant declare "je passe" pour ce jour
    private readonly HashSet<string> passedHeroes = new HashSet<string>();

    internal Dictionary<string, HashSet<string>> Adjacency => adjacency;

    public DayNightCycle(TurnController tc, Dictionary<string, HashSet<string>> adjacency, string citadelleId)
    {
        this.tc = tc;
        this.adjacency = adjacency;
        this.citadelleId = citadelleId;
        ComputeDistances();
    }

    // --- BFS depuis la Citadelle : distance de chaque region ---
    private void ComputeDistances()
    {
        distanceToCitadelle = new Dictionary<string, int>();
        if (!adjacency.ContainsKey(citadelleId)) return;

        distanceToCitadelle[citadelleId] = 0;
        var queue = new Queue<string>();
        queue.Enqueue(citadelleId);

        while (queue.Count > 0)
        {
            string cur = queue.Dequeue();
            foreach (string n in adjacency[cur])
            {
                if (!distanceToCitadelle.ContainsKey(n))
                {
                    distanceToCitadelle[n] = distanceToCitadelle[cur] + 1;
                    queue.Enqueue(n);
                }
            }
        }
    }

    // --- Le jour ---

    // Un heros peut-il encore agir ? (vivant, n'a pas passe, a de quoi depenser)
    public bool CanHeroAct(HeroState h)
    {
        return !h.IsDown
            && !passedHeroes.Contains(h.heroId)
            && h.CanSpendCycle;
    }

    public bool AnyHeroCanAct() => tc.state.heroes.Any(CanHeroAct);

    // Action : deplacer un heros. Delegue a GameState pour les regles de cout.
    public ActionResult MoveHero(string heroId, string targetRegionId)
    {
        if (tc.phase != GamePhase.Day)
            return ActionResult.Fail("Ce n'est pas le jour.");

        HeroState h = tc.state.GetHero(heroId);
        if (h == null) return ActionResult.Fail($"Heros '{heroId}' introuvable.");
        if (!CanHeroAct(h)) return ActionResult.Fail($"{heroId} ne peut plus agir aujourd'hui.");

        ActionResult r = tc.state.MoveHero(heroId, targetRegionId);
        if (r.success)
        {
            tc.log.Add(r.message);

            // Evenements declenches par l'entree dans la region
            if (tc.eventEngine != null)
                foreach (string m in tc.eventEngine.OnHeroEnterRegion(heroId, targetRegionId))
                    tc.log.Add(m);

            tc.victory.CheckVictory();
        }

        CheckNightFalls();
        return r;
    }

    // Action : deplacer un heros vers une region non forcement adjacente.
    // Il avance region par region le long du chemin le moins cher, en
    // depensant ses Cycles a chaque entree, et s'arrete des qu'il n'a plus
    // de quoi payer la case suivante (meme s'il n'a pas atteint la cible).
    public ActionResult MoveHeroTowards(string heroId, string targetRegionId)
    {
        if (tc.phase != GamePhase.Day)
            return ActionResult.Fail("Ce n'est pas le jour.");

        HeroState h = tc.state.GetHero(heroId);
        if (h == null) return ActionResult.Fail($"Heros '{heroId}' introuvable.");
        if (!CanHeroAct(h)) return ActionResult.Fail($"{heroId} ne peut plus agir aujourd'hui.");
        if (h.currentRegionId == targetRegionId) return ActionResult.Fail("Deja sur place.");

        List<string> path = tc.state.FindPath(h.currentRegionId, targetRegionId);
        if (path == null || path.Count == 0)
            return ActionResult.Fail($"Aucun chemin vers '{targetRegionId}'.");

        string lastReached = h.currentRegionId;
        int steps = 0;

        foreach (string step in path)
        {
            ActionResult r = tc.state.MoveHero(heroId, step);
            if (!r.success) break;

            tc.log.Add(r.message);
            lastReached = step;
            steps++;

            if (tc.eventEngine != null)
                foreach (string m in tc.eventEngine.OnHeroEnterRegion(heroId, step))
                    tc.log.Add(m);

            tc.victory.CheckVictory();
            if (tc.phase == GamePhase.GameOver) break;
        }

        CheckNightFalls();

        if (steps == 0)
            return ActionResult.Fail($"Pas assez de Cycles pour avancer vers '{targetRegionId}'.");

        if (lastReached == targetRegionId)
            return ActionResult.Ok($"{heroId} rejoint {targetRegionId} en {steps} deplacement(s).");

        return ActionResult.Ok(
            $"{heroId} avance vers {targetRegionId} et s'arrete a {lastReached} " +
            $"({steps} deplacement(s), plus assez de Cycles pour continuer).");
    }

    // Action : un heros declare qu'il ne fera plus rien aujourd'hui.
    public ActionResult PassHero(string heroId)
    {
        if (tc.phase != GamePhase.Day)
            return ActionResult.Fail("Ce n'est pas le jour.");

        HeroState h = tc.state.GetHero(heroId);
        if (h == null) return ActionResult.Fail($"Heros '{heroId}' introuvable.");

        passedHeroes.Add(heroId);
        tc.log.Add($"{heroId} passe son tour.");
        CheckNightFalls();
        return ActionResult.Ok($"{heroId} passe.");
    }

    public void CheckNightFalls()
    {
        if (tc.phase == GamePhase.Day && !AnyHeroCanAct())
        {
            tc.phase = GamePhase.Night;
            tc.log.Add("--- La nuit tombe ---");
        }
    }

    // --- Progression de la Rouille : TOUJOURS cran par cran ---
    // Chaque cran peut declencher un evenement scenarise.
    public void AdvanceRust(int amount)
    {
        for (int i = 0; i < amount; i++)
        {
            tc.state.rustLevel++;
            tc.log.Add($"Rouille -> {tc.state.rustLevel}/{tc.state.rustLossThreshold}");

            if (tc.eventEngine != null)
            {
                foreach (string m in tc.eventEngine.OnRustStep(tc.state.rustLevel))
                    tc.log.Add(m);
            }

            if (tc.state.rustLevel >= tc.state.rustLossThreshold) return; // inutile d'aller plus loin
        }
    }

    // --- La nuit ---

    // Prochaine region vers la Citadelle depuis 'from' (null si deja arrivee)
    private string StepTowardCitadelle(string from)
    {
        if (!distanceToCitadelle.ContainsKey(from)) return null;
        int d = distanceToCitadelle[from];

        // On trie pour un comportement deterministe quand plusieurs
        // voisins sont a egale distance.
        var candidates = adjacency[from]
            .Where(n => distanceToCitadelle.ContainsKey(n) && distanceToCitadelle[n] < d)
            .OrderBy(n => n)
            .ToList();

        return candidates.Count > 0 ? candidates[0] : null;
    }

    // Resout la nuit entiere. A appeler quand phase == Night.
    public void RunNight()
    {
        if (tc.phase != GamePhase.Night) return;

        tc.log.Add($"=== NUIT {tc.day} ===");

        // 1) Les creatures deja presentes avancent, ordre croissant de moveOrder.
        //    AVANT la progression de la Rouille : une creature qui vient d'apparaitre
        //    (evenement declenche par le palier de Rouille ci-dessous) ne doit pas
        //    bouger la nuit meme de son apparition, seulement la nuit suivante.
        MoveCreatures();

        // 2) La Rouille progresse (cran par cran, evenements compris : c'est ici
        //    qu'une nouvelle creature peut apparaitre pour la Chronique)
        AdvanceRust(tc.rustPerNight);

        // 3) Conditions de defaite
        if (tc.state.rustLevel >= tc.state.rustLossThreshold)
        {
            tc.phase = GamePhase.GameOver;
            tc.endReason = GameEndReason.RustMax;
            tc.log.Add("DEFAITE : la Rouille a submerge la Citadelle.");
            return;
        }
        if (tc.state.heroes.All(h => h.IsDown))
        {
            tc.phase = GamePhase.GameOver;
            tc.endReason = GameEndReason.AllHeroesDown;
            tc.log.Add("DEFAITE : tous les Veilleurs sont tombes.");
            return;
        }

        // 4) L'aube : rechargement
        foreach (var h in tc.state.heroes)
        {
            if (h.IsDown) continue;
            h.cyclesRemaining = tc.cyclesPerDay;
        }
        passedHeroes.Clear();

        tc.day++;
        tc.phase = GamePhase.Day;
        tc.log.Add($"--- Aube du jour {tc.day} : Cycles recharges ---");
    }

    private void MoveCreatures()
    {
        var sorted = tc.creatures.Where(c => !c.IsDown)
                              .OrderBy(c => c.moveOrder)
                              .ToList();
        var breached = new List<CreatureState>();

        foreach (var c in sorted)
        {
            if (breached.Contains(c)) continue;
            if (c.stationary) continue; // garde son poste (ex : gardienne d'un objet)

            string cur = c.currentRegionId;
            int jumps = 0;
            int guard = 0;

            // Avance d'une case ; si occupee, saute a la suivante, etc.
            while (guard++ < 50)
            {
                string next = StepTowardCitadelle(cur);
                if (next == null) break;              // deja au bout

                if (next == citadelleId) { cur = next; break; }

                bool occupied = tc.creatures.Any(o =>
                    o != c && !o.IsDown && !breached.Contains(o) && o.currentRegionId == next);

                cur = next;
                if (!occupied) break;
                jumps++;
            }

            if (cur == citadelleId)
            {
                breached.Add(c);
                tc.log.Add($"{c.displayName} atteint le Coeur-Citadelle ! Elle disparait.");
                AdvanceRust(tc.rustPerBreach);
            }
            else
            {
                string jumpInfo = jumps > 0 ? $" (a saute {jumps} case(s) occupee(s))" : "";
                tc.log.Add($"{c.displayName} : {c.currentRegionId} -> {cur}{jumpInfo}");
                c.currentRegionId = cur;
            }
        }

        foreach (var b in breached) tc.creatures.Remove(b);
    }

    // Utilitaire : distance d'une region a la Citadelle (pour l'affichage)
    public int DistanceToCitadelle(string regionId)
    {
        return distanceToCitadelle.ContainsKey(regionId) ? distanceToCitadelle[regionId] : -1;
    }
}
