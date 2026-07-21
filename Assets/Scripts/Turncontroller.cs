using System.Collections.Generic;
using System.Linq;

// C# PUR : le chef d'orchestre de la boucle de jeu.
// Machine a etats, comme CombatController : il n'avance pas tout seul,
// ce sont les joueurs (ou l'UI) qui declenchent les actions.
//
// LE JOUR : ordre libre. N'importe quel heros peut se deplacer, attaquer
//   ou passer. Chaque action consomme des Cycles (cascade normal -> bonus).
// LA NUIT : tombe quand plus aucun heros ne peut ou ne veut agir. Elle
//   enchaine automatiquement : Rouille +N, deplacement des creatures
//   (ordre croissant de moveOrder, saut des cases occupees, +N Rouille et
//   disparition si elles atteignent la Citadelle), verification de defaite,
//   puis rechargement des Cycles et des bonus.

public enum GamePhase { Day, AwaitingCombatParticipants, Combat, Night, GameOver }
public enum GameEndReason { None, RustMax, AllHeroesDown, Victory }

// Etat d'une creature en jeu (distinct de CreatureData, la fiche de reference)
public class CreatureState
{
    public string instanceId;      // identifiant unique de cette creature
    public string typeId;          // ex: "sentinelle"
    public string displayName;
    public string currentRegionId;
    public int moveOrder;
    public int willpower;
    public int maxWillpower;      // pour la regeneration apres une fuite
    public int numDice;
    public int dieMax;
    public int attackPower;       // bonus fixe ajoute au meilleur de

    public bool IsDown => willpower <= 0;
}

public class TurnController
{
    public int day = 1;
    public GamePhase phase = GamePhase.Day;
    public GameEndReason endReason = GameEndReason.None;
    public List<string> log = new List<string>();

    public GameState state;
    public List<CreatureState> creatures = new List<CreatureState>();

    // Parametres regles
    public int cyclesPerDay = 6;
    public int bonusCyclesPerDay = 3;
    public int rustPerNight = 1;
    public int rustPerBreach = 1;      // Rouille gagnee quand une creature atteint la Citadelle
    public int rustPerKill = 1;        // Rouille gagnee quand les heros tuent une creature

    private Dictionary<string, int> distanceToCitadelle;
    private Dictionary<string, HashSet<string>> adjacency;
    private string citadelleId;

    // Heros ayant declare "je passe" pour ce jour
    private HashSet<string> passedHeroes = new HashSet<string>();

    // Objets poses au sol, par region
    private Dictionary<string, List<string>> itemsOnGround = new Dictionary<string, List<string>>();

    // Condition de victoire : cet objet doit se trouver dans cette region
    public string victoryItemId;
    public string victoryRegionId;

    // --- Etat du combat en cours ---
    public CombatController activeCombat;              // null hors combat
    public CreatureState combatTarget;                 // creature attaquee
    public List<string> pendingParticipants = new List<string>();  // heros a qui on demande
    private List<CombatHero> combatParticipants = new List<CombatHero>();
    private Dictionary<string, HeroState> combatSourceHeroes = new Dictionary<string, HeroState>();
    private IDiceRoller dice;

    // Moteur d'evenements scenarises (piste narrative de Rouille)
    public ChronicleEventEngine eventEngine;

    // Le des utilise pour les combats (injectable pour les tests)
    public void SetDiceRoller(IDiceRoller roller) => dice = roller;

    public TurnController(GameState state,
                          Dictionary<string, HashSet<string>> adjacency,
                          string citadelleId)
    {
        this.state = state;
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

    public bool AnyHeroCanAct() => state.heroes.Any(CanHeroAct);

    // Action : deplacer un heros. Delegue a GameState pour les regles de cout.
    public ActionResult MoveHero(string heroId, string targetRegionId)
    {
        if (phase != GamePhase.Day)
            return ActionResult.Fail("Ce n'est pas le jour.");

        HeroState h = state.GetHero(heroId);
        if (h == null) return ActionResult.Fail($"Heros '{heroId}' introuvable.");
        if (!CanHeroAct(h)) return ActionResult.Fail($"{heroId} ne peut plus agir aujourd'hui.");

        ActionResult r = state.MoveHero(heroId, targetRegionId);
        if (r.success)
        {
            log.Add(r.message);

            // Evenements declenches par l'entree dans la region
            if (eventEngine != null)
                foreach (string m in eventEngine.OnHeroEnterRegion(heroId, targetRegionId))
                    log.Add(m);

            CheckVictory();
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
        if (phase != GamePhase.Day)
            return ActionResult.Fail("Ce n'est pas le jour.");

        HeroState h = state.GetHero(heroId);
        if (h == null) return ActionResult.Fail($"Heros '{heroId}' introuvable.");
        if (!CanHeroAct(h)) return ActionResult.Fail($"{heroId} ne peut plus agir aujourd'hui.");
        if (h.currentRegionId == targetRegionId) return ActionResult.Fail("Deja sur place.");

        List<string> path = state.FindPath(h.currentRegionId, targetRegionId);
        if (path == null || path.Count == 0)
            return ActionResult.Fail($"Aucun chemin vers '{targetRegionId}'.");

        string lastReached = h.currentRegionId;
        int steps = 0;

        foreach (string step in path)
        {
            ActionResult r = state.MoveHero(heroId, step);
            if (!r.success) break;

            log.Add(r.message);
            lastReached = step;
            steps++;

            if (eventEngine != null)
                foreach (string m in eventEngine.OnHeroEnterRegion(heroId, step))
                    log.Add(m);

            CheckVictory();
            if (phase == GamePhase.GameOver) break;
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
        if (phase != GamePhase.Day)
            return ActionResult.Fail("Ce n'est pas le jour.");

        HeroState h = state.GetHero(heroId);
        if (h == null) return ActionResult.Fail($"Heros '{heroId}' introuvable.");

        passedHeroes.Add(heroId);
        log.Add($"{heroId} passe son tour.");
        CheckNightFalls();
        return ActionResult.Ok($"{heroId} passe.");
    }

    // Les creatures presentes sur la region d'un heros (cibles d'attaque)
    public List<CreatureState> CreaturesAt(string regionId)
    {
        return creatures.Where(c => c.currentRegionId == regionId && !c.IsDown).ToList();
    }


    // ===================== COMBAT =====================

    // Etape 1 : un joueur declenche une attaque sur une creature presente.
    // On liste les heros qui PEUVENT participer, puis on attend leurs reponses.
    public ActionResult AttackCreature(string creatureInstanceId)
    {
        if (phase != GamePhase.Day)
            return ActionResult.Fail("Ce n'est pas le jour.");

        CreatureState target = creatures.FirstOrDefault(c => c.instanceId == creatureInstanceId && !c.IsDown);
        if (target == null) return ActionResult.Fail("Creature introuvable.");

        var nearby = adjacency.ContainsKey(target.currentRegionId)
            ? adjacency[target.currentRegionId]
            : new HashSet<string>();

        // Heros presents sur la meme region, vivants, encore capables d'agir,
        // + heros a distance de tir (Ranged) dans une region adjacente : ils
        // soutiennent le combat sans s'y deplacer (pas de Cycle depense).
        var eligible = state.heroes
            .Where(h => CanHeroAct(h) && (
                h.currentRegionId == target.currentRegionId ||
                (nearby.Contains(h.currentRegionId) && GetHeroRange(h) == CombatRange.Ranged)))
            .Select(h => h.heroId)
            .ToList();

        if (eligible.Count == 0)
            return ActionResult.Fail("Aucun heros ne peut engager ce combat.");

        combatTarget = target;
        pendingParticipants = eligible;
        combatParticipants.Clear();
        combatSourceHeroes.Clear();
        phase = GamePhase.AwaitingCombatParticipants;

        log.Add($"Combat contre {target.displayName} : {string.Join(", ", eligible)} peuvent participer.");
        return ActionResult.Ok("En attente des participants.");
    }

    // Etape 2 : chaque heros eligible repond (participe ou non).
    public ActionResult SetParticipation(string heroId, bool participates)
    {
        if (phase != GamePhase.AwaitingCombatParticipants)
            return ActionResult.Fail("Aucun combat en preparation.");
        if (!pendingParticipants.Contains(heroId))
            return ActionResult.Fail($"{heroId} n'est pas concerne.");

        HeroState h = state.GetHero(heroId);
        if (participates && h != null)
        {
            var ch = new CombatHero
            {
                name = h.heroId,
                numDice = GetHeroNumDice(h),
                dieMax = GetHeroDieMax(h),
                attackPower = GetHeroAttackPower(h),
                willpower = h.willpower,
                cyclesRemaining = h.cyclesRemaining,
                bonusCyclesLeft = h.bonusCyclesLeft,
                range = GetHeroRange(h),
                ability = GetHeroAbility(h),
                retired = false
            };
            combatParticipants.Add(ch);
            combatSourceHeroes[h.heroId] = h;
            log.Add($"{heroId} rejoint le combat.");
        }
        else
        {
            log.Add($"{heroId} reste en retrait.");
        }

        pendingParticipants.Remove(heroId);

        if (pendingParticipants.Count == 0)
            StartCombat();

        return ActionResult.Ok();
    }

    private void StartCombat()
    {
        // La creature a pu disparaitre entre-temps (deplacement nocturne,
        // breche a la Citadelle...). On ne demarre pas un combat fantome.
        if (combatTarget == null || !creatures.Contains(combatTarget))
        {
            log.Add("La creature n'est plus la : combat annule.");
            combatTarget = null;
            combatParticipants.Clear();
            phase = GamePhase.Day;
            return;
        }

        if (combatParticipants.Count == 0)
        {
            log.Add("Personne ne combat -- l'attaque est annulee.");
            combatTarget = null;
            phase = GamePhase.Day;
            return;
        }

        var enemy = new CombatEnemy
        {
            name = combatTarget.displayName,
            numDice = combatTarget.numDice,
            dieMax = combatTarget.dieMax,
            attackPower = combatTarget.attackPower,
            willpower = combatTarget.willpower,
            maxWillpower = combatTarget.maxWillpower
        };

        if (dice == null) dice = new SystemDiceRoller();
        activeCombat = new CombatController(combatParticipants, enemy, dice);
        phase = GamePhase.Combat;

        // Le combat peut deja etre resolu si aucune decision n'est requise
        PumpCombat();
    }

    // Fait avancer le combat tant qu'aucune decision joueur n'est requise.
    // GARDE-FOU : un combat ne peut pas depasser un nombre raisonnable de
    // rounds. Sans cette limite, un etat ou personne ne perd de volonte
    // gele Unity (boucle infinie dans le thread principal).
    private const int MaxCombatRounds = 60;

    private void PumpCombat()
    {
        int guard = 0;

        while (activeCombat != null
               && activeCombat.status == CombatStatus.ReadyToRoll
               && guard++ < MaxCombatRounds)
        {
            activeCombat.RollRound();
        }

        if (guard >= MaxCombatRounds && activeCombat != null)
        {
            log.Add("[!] Combat interrompu : trop de rounds sans issue. " +
                    "Les heros se retirent.");
            foreach (var h in activeCombat.heroes) h.retired = true;
            activeCombat.status = CombatStatus.Finished;
            activeCombat.outcome = CombatFinalOutcome.Fled;
        }

        if (activeCombat != null && activeCombat.status == CombatStatus.Finished)
            EndCombat();
    }

    // Relais des decisions de combat (l'UI appelle ces methodes)
    public ActionResult CombatUseBonusCycle(string heroId)
    {
        if (phase != GamePhase.Combat || activeCombat == null)
            return ActionResult.Fail("Aucun combat en cours.");
        activeCombat.DecidePuiseBonus(heroId);
        PumpCombat();
        return ActionResult.Ok();
    }

    public ActionResult CombatRetire(string heroId)
    {
        if (phase != GamePhase.Combat || activeCombat == null)
            return ActionResult.Fail("Aucun combat en cours.");
        activeCombat.DecideRetire(heroId);
        PumpCombat();
        return ActionResult.Ok();
    }

    // Etape finale : RECONCILIATION.
    // On repercute volonte / cycles / bonus des CombatHero vers les HeroState,
    // et on retire la creature si elle est vaincue.
    private void EndCombat()
    {
        foreach (var ch in combatParticipants)
        {
            if (combatSourceHeroes.TryGetValue(ch.name, out HeroState h))
            {
                h.willpower = ch.willpower;
                h.cyclesRemaining = ch.cyclesRemaining;
                h.bonusCyclesLeft = ch.bonusCyclesLeft;
            }
        }

        foreach (string line in activeCombat.log) log.Add(line);

        if (combatTarget == null)
        {
            // Rien a reconcilier cote creature
            activeCombat = null;
            combatParticipants.Clear();
            combatSourceHeroes.Clear();
            phase = GamePhase.Day;
            CheckNightFalls();
            return;
        }

        if (activeCombat.outcome == CombatFinalOutcome.HeroesWin)
        {
            log.Add($"{combatTarget.displayName} est vaincue.");
            string killedType = combatTarget.typeId;
            string killedRegion = combatTarget.currentRegionId;
            creatures.Remove(combatTarget);

            // Evenements declenches par la mort de la creature
            if (eventEngine != null)
                foreach (string m in eventEngine.OnCreatureKilled(killedType, killedRegion))
                    log.Add(m);

            // Tuer une creature fait avancer la piste narrative :
            // le combat n'est jamais gratuit. Passe par AdvanceRust pour
            // que les evenements scenarises se declenchent aussi.
            AdvanceRust(rustPerKill);
        }
        else if (activeCombat.outcome == CombatFinalOutcome.Fled)
        {
            combatTarget.willpower = activeCombat.enemy.willpower; // regeneree
        }
        else
        {
            combatTarget.willpower = activeCombat.enemy.willpower;
        }

        activeCombat = null;
        combatTarget = null;
        combatParticipants.Clear();
        combatSourceHeroes.Clear();

        phase = GamePhase.Day;
        CheckNightFalls();
    }

    // --- Caracteristiques des heros ---
    // Renseignees depuis HeroData au demarrage ; valeurs par defaut sinon.
    private Dictionary<string, HeroData> heroDataById = new Dictionary<string, HeroData>();
    public void RegisterHeroData(string heroId, HeroData data) => heroDataById[heroId] = data;

    // Fiche complete d'un heros (portrait, couleur de pion, aptitude...).
    // Utilisee par l'interface, sans dupliquer les donnees.
    public HeroData GetHeroData(string heroId) =>
        heroDataById.TryGetValue(heroId, out var d) ? d : null;

    private int GetHeroNumDice(HeroState h) =>
        heroDataById.TryGetValue(h.heroId, out var d) ? d.numDice : 2;
    private int GetHeroDieMax(HeroState h) =>
        heroDataById.TryGetValue(h.heroId, out var d) ? d.dieMax : 6;
    private int GetHeroAttackPower(HeroState h) =>
        heroDataById.TryGetValue(h.heroId, out var d) ? d.attackPower : 2;
    private CombatRange GetHeroRange(HeroState h) =>
        heroDataById.TryGetValue(h.heroId, out var d) ? d.range : CombatRange.Melee;
    private HeroAbility GetHeroAbility(HeroState h) =>
        heroDataById.TryGetValue(h.heroId, out var d) ? d.ability : HeroAbility.None;


    // ===================== OBJETS =====================

    public void PlaceItemOnGround(string itemId, string regionId)
    {
        if (!itemsOnGround.ContainsKey(regionId))
            itemsOnGround[regionId] = new List<string>();
        itemsOnGround[regionId].Add(itemId);
    }

    public List<string> ItemsAt(string regionId)
    {
        return itemsOnGround.ContainsKey(regionId)
            ? new List<string>(itemsOnGround[regionId])
            : new List<string>();
    }

    // Ramassage MANUEL : le joueur clique explicitement.
    public ActionResult PickUpItem(string heroId, string itemId)
    {
        if (phase != GamePhase.Day)
            return ActionResult.Fail("Ce n'est pas le jour.");

        HeroState h = state.GetHero(heroId);
        if (h == null) return ActionResult.Fail($"Heros '{heroId}' introuvable.");

        string region = h.currentRegionId;
        if (!itemsOnGround.ContainsKey(region) || !itemsOnGround[region].Contains(itemId))
            return ActionResult.Fail($"'{itemId}' n'est pas ici.");

        itemsOnGround[region].Remove(itemId);
        h.inventory.Add(itemId);
        log.Add($"{heroId} ramasse {itemId}.");

        CheckVictory();
        return ActionResult.Ok($"{itemId} ramasse.");
    }

    // ===================== VICTOIRE =====================

    // Verifie si l'objectif de la Chronique est atteint : l'objet de
    // victoire est porte par un heros present dans la region cible.
    public void CheckVictory()
    {
        if (phase == GamePhase.GameOver) return;
        if (string.IsNullOrEmpty(victoryItemId) || string.IsNullOrEmpty(victoryRegionId)) return;

        bool delivered = state.heroes.Any(h =>
            !h.IsDown
            && h.currentRegionId == victoryRegionId
            && h.inventory.Contains(victoryItemId));

        if (delivered)
        {
            phase = GamePhase.GameOver;
            endReason = GameEndReason.Victory;
            log.Add("*** VICTOIRE : la Chronique est accomplie ! ***");
        }
    }

    private void CheckNightFalls()
    {
        if (phase == GamePhase.Day && !AnyHeroCanAct())
        {
            phase = GamePhase.Night;
            log.Add("--- La nuit tombe ---");
        }
    }

    // --- Progression de la Rouille : TOUJOURS cran par cran ---
    // Chaque cran peut declencher un evenement scenarise.
    public void AdvanceRust(int amount)
    {
        for (int i = 0; i < amount; i++)
        {
            state.rustLevel++;
            log.Add($"Rouille -> {state.rustLevel}/{state.rustLossThreshold}");

            if (eventEngine != null)
            {
                foreach (string m in eventEngine.OnRustStep(state.rustLevel))
                    log.Add(m);
            }

            if (state.rustLevel >= state.rustLossThreshold) return; // inutile d'aller plus loin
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
        if (phase != GamePhase.Night) return;

        log.Add($"=== NUIT {day} ===");

        // 1) La Rouille progresse (cran par cran, evenements compris)
        AdvanceRust(rustPerNight);

        // 2) Les creatures avancent, ordre croissant de moveOrder
        MoveCreatures();

        // 3) Conditions de defaite
        if (state.rustLevel >= state.rustLossThreshold)
        {
            phase = GamePhase.GameOver;
            endReason = GameEndReason.RustMax;
            log.Add("DEFAITE : la Rouille a submerge la Citadelle.");
            return;
        }
        if (state.heroes.All(h => h.IsDown))
        {
            phase = GamePhase.GameOver;
            endReason = GameEndReason.AllHeroesDown;
            log.Add("DEFAITE : tous les Veilleurs sont tombes.");
            return;
        }

        // 4) L'aube : rechargement
        foreach (var h in state.heroes)
        {
            if (h.IsDown) continue;
            h.cyclesRemaining = cyclesPerDay;
            h.bonusCyclesLeft = bonusCyclesPerDay;
        }
        passedHeroes.Clear();

        day++;
        phase = GamePhase.Day;
        log.Add($"--- Aube du jour {day} : Cycles et bonus recharges ---");
    }

    private void MoveCreatures()
    {
        var sorted = creatures.Where(c => !c.IsDown)
                              .OrderBy(c => c.moveOrder)
                              .ToList();
        var breached = new List<CreatureState>();

        foreach (var c in sorted)
        {
            if (breached.Contains(c)) continue;

            string cur = c.currentRegionId;
            int jumps = 0;
            int guard = 0;

            // Avance d'une case ; si occupee, saute a la suivante, etc.
            while (guard++ < 50)
            {
                string next = StepTowardCitadelle(cur);
                if (next == null) break;              // deja au bout

                if (next == citadelleId) { cur = next; break; }

                bool occupied = creatures.Any(o =>
                    o != c && !o.IsDown && !breached.Contains(o) && o.currentRegionId == next);

                cur = next;
                if (!occupied) break;
                jumps++;
            }

            if (cur == citadelleId)
            {
                breached.Add(c);
                log.Add($"{c.displayName} atteint le Coeur-Citadelle ! Elle disparait.");
                AdvanceRust(rustPerBreach);
            }
            else
            {
                string jumpInfo = jumps > 0 ? $" (a saute {jumps} case(s) occupee(s))" : "";
                log.Add($"{c.displayName} : {c.currentRegionId} -> {cur}{jumpInfo}");
                c.currentRegionId = cur;
            }
        }

        foreach (var b in breached) creatures.Remove(b);
    }

    // Utilitaire : distance d'une region a la Citadelle (pour l'affichage)
    public int DistanceToCitadelle(string regionId)
    {
        return distanceToCitadelle.ContainsKey(regionId) ? distanceToCitadelle[regionId] : -1;
    }
}