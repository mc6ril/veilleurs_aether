using System.Collections.Generic;
using System.Linq;

// Le combat : de la proposition d'attaque (heros eligibles) a la
// reconciliation de fin de combat (volonte/cycles reportes sur les
// HeroState, creature retiree si vaincue).
internal class CombatEngagement
{
    private readonly TurnController tc;

    public CombatController activeCombat;              // null hors combat
    public CreatureState combatTarget;                 // creature attaquee
    public List<string> pendingParticipants = new List<string>();  // heros a qui on demande
    private List<CombatHero> combatParticipants = new List<CombatHero>();
    private Dictionary<string, HeroState> combatSourceHeroes = new Dictionary<string, HeroState>();
    private IDiceRoller dice;

    // --- Caracteristiques des heros ---
    // Renseignees depuis HeroData au demarrage ; valeurs par defaut sinon.
    private Dictionary<string, HeroData> heroDataById = new Dictionary<string, HeroData>();

    public CombatEngagement(TurnController tc)
    {
        this.tc = tc;
    }

    // Le des utilise pour les combats (injectable pour les tests)
    public void SetDiceRoller(IDiceRoller roller) => dice = roller;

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

    // Etape 1 : un joueur declenche une attaque sur une creature presente.
    // On liste les heros qui PEUVENT participer, puis on attend leurs reponses.
    public ActionResult AttackCreature(string creatureInstanceId)
    {
        if (tc.phase != GamePhase.Day)
            return ActionResult.Fail("Ce n'est pas le jour.");

        CreatureState target = tc.creatures.FirstOrDefault(c => c.instanceId == creatureInstanceId && !c.IsDown);
        if (target == null) return ActionResult.Fail("Creature introuvable.");

        var adjacency = tc.dayNight.Adjacency;
        var nearby = adjacency.ContainsKey(target.currentRegionId)
            ? adjacency[target.currentRegionId]
            : new HashSet<string>();

        // Heros presents sur la meme region, vivants, encore capables d'agir,
        // + heros a distance de tir (Ranged) dans une region adjacente : ils
        // soutiennent le combat sans s'y deplacer (pas de Cycle depense).
        var eligible = tc.state.heroes
            .Where(h => tc.dayNight.CanHeroAct(h) && (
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
        tc.phase = GamePhase.AwaitingCombatParticipants;

        tc.log.Add($"Combat contre {target.displayName} : {string.Join(", ", eligible)} peuvent participer.");
        return ActionResult.Ok("En attente des participants.");
    }

    // Etape 2 : chaque heros eligible repond (participe ou non).
    public ActionResult SetParticipation(string heroId, bool participates)
    {
        if (tc.phase != GamePhase.AwaitingCombatParticipants)
            return ActionResult.Fail("Aucun combat en preparation.");
        if (!pendingParticipants.Contains(heroId))
            return ActionResult.Fail($"{heroId} n'est pas concerne.");

        HeroState h = tc.state.GetHero(heroId);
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
                range = GetHeroRange(h),
                ability = GetHeroAbility(h),
                retired = false
            };
            combatParticipants.Add(ch);
            combatSourceHeroes[h.heroId] = h;
            tc.log.Add($"{heroId} rejoint le combat.");
        }
        else
        {
            tc.log.Add($"{heroId} reste en retrait.");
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
        if (combatTarget == null || !tc.creatures.Contains(combatTarget))
        {
            tc.log.Add("La creature n'est plus la : combat annule.");
            combatTarget = null;
            combatParticipants.Clear();
            tc.phase = GamePhase.Day;
            return;
        }

        if (combatParticipants.Count == 0)
        {
            tc.log.Add("Personne ne combat -- l'attaque est annulee.");
            combatTarget = null;
            tc.phase = GamePhase.Day;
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
        tc.phase = GamePhase.Combat;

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
            tc.log.Add("[!] Combat interrompu : trop de rounds sans issue. " +
                    "Les heros se retirent.");
            foreach (var h in activeCombat.heroes) h.retired = true;
            activeCombat.status = CombatStatus.Finished;
            activeCombat.outcome = CombatFinalOutcome.Fled;
        }

        if (activeCombat != null && activeCombat.status == CombatStatus.Finished)
            EndCombat();
    }

    // Etape finale : RECONCILIATION.
    // On repercute volonte / cycles des CombatHero vers les HeroState,
    // et on retire la creature si elle est vaincue.
    private void EndCombat()
    {
        foreach (var ch in combatParticipants)
        {
            if (combatSourceHeroes.TryGetValue(ch.name, out HeroState h))
            {
                h.willpower = ch.willpower;
                h.cyclesRemaining = ch.cyclesRemaining;
            }
        }

        foreach (string line in activeCombat.log) tc.log.Add(line);

        if (combatTarget == null)
        {
            // Rien a reconcilier cote creature
            activeCombat = null;
            combatParticipants.Clear();
            combatSourceHeroes.Clear();
            tc.phase = GamePhase.Day;
            tc.dayNight.CheckNightFalls();
            return;
        }

        if (activeCombat.outcome == CombatFinalOutcome.HeroesWin)
        {
            tc.log.Add($"{combatTarget.displayName} est vaincue.");
            string killedType = combatTarget.typeId;
            string killedRegion = combatTarget.currentRegionId;
            tc.creatures.Remove(combatTarget);

            // Evenements declenches par la mort de la creature
            if (tc.eventEngine != null)
                foreach (string m in tc.eventEngine.OnCreatureKilled(killedType, killedRegion))
                    tc.log.Add(m);

            // Tuer une creature fait avancer la piste narrative :
            // le combat n'est jamais gratuit. Passe par AdvanceRust pour
            // que les evenements scenarises se declenchent aussi.
            tc.dayNight.AdvanceRust(tc.rustPerKill);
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

        tc.phase = GamePhase.Day;
        tc.dayNight.CheckNightFalls();
    }
}
