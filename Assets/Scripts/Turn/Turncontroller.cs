using System.Collections.Generic;
using System.Linq;

// C# PUR : le chef d'orchestre de la boucle de jeu.
// Machine a etats, comme CombatController : il n'avance pas tout seul,
// ce sont les joueurs (ou l'UI) qui declenchent les actions.
//
// Facade fine (meme patron que MapView) : l'etat partage (parametres de
// regles, etat de partie) reste ici ; le travail est delegue aux
// sous-classes :
//  - DayNightCycle     : le jour (deplacement, passage) et la nuit
//                         (Rouille, deplacement des creatures, aube)
//  - CombatEngagement  : proposition d'attaque -> participants -> combat
//  - LootController    : objets poses au sol
//  - VictoryChecker     : condition de victoire de la Chronique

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
    public bool stationary;       // si vrai, ne se deplace jamais la nuit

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
    public int rustPerNight = 1;
    public int rustPerBreach = 1;      // Rouille gagnee quand une creature atteint la Citadelle
    public int rustPerKill = 1;        // Rouille gagnee quand les heros tuent une creature

    // Condition de victoire : cet objet doit se trouver dans cette region
    public string victoryItemId;
    public string victoryRegionId;

    // Moteur d'evenements scenarises (piste narrative de Rouille)
    public ChronicleEventEngine eventEngine;

    internal readonly DayNightCycle dayNight;
    internal readonly CombatEngagement combat;
    internal readonly LootController loot;
    internal readonly VictoryChecker victory;

    // --- Etat du combat en cours (lecture seule depuis l'exterieur) ---
    public CombatController activeCombat => combat.activeCombat;
    public CreatureState combatTarget => combat.combatTarget;
    public List<string> pendingParticipants => combat.pendingParticipants;

    // Le des utilise pour les combats (injectable pour les tests)
    public void SetDiceRoller(IDiceRoller roller) => combat.SetDiceRoller(roller);

    public TurnController(GameState state,
                          Dictionary<string, HashSet<string>> adjacency,
                          string citadelleId)
    {
        this.state = state;
        dayNight = new DayNightCycle(this, adjacency, citadelleId);
        combat = new CombatEngagement(this);
        loot = new LootController(this);
        victory = new VictoryChecker(this);
    }

    // --- Le jour ---

    public bool CanHeroAct(HeroState h) => dayNight.CanHeroAct(h);
    public bool AnyHeroCanAct() => dayNight.AnyHeroCanAct();
    public ActionResult MoveHero(string heroId, string targetRegionId) => dayNight.MoveHero(heroId, targetRegionId);
    public ActionResult MoveHeroTowards(string heroId, string targetRegionId) => dayNight.MoveHeroTowards(heroId, targetRegionId);
    public ActionResult PassHero(string heroId) => dayNight.PassHero(heroId);
    public void RunNight() => dayNight.RunNight();
    public void AdvanceRust(int amount) => dayNight.AdvanceRust(amount);
    public int DistanceToCitadelle(string regionId) => dayNight.DistanceToCitadelle(regionId);

    // Les creatures presentes sur la region d'un heros (cibles d'attaque)
    public List<CreatureState> CreaturesAt(string regionId) =>
        creatures.Where(c => c.currentRegionId == regionId && !c.IsDown).ToList();

    // ===================== COMBAT =====================

    public ActionResult AttackCreature(string creatureInstanceId) => combat.AttackCreature(creatureInstanceId);
    public ActionResult SetParticipation(string heroId, bool participates) => combat.SetParticipation(heroId, participates);

    // Fiche complete d'un heros (portrait, couleur de pion, aptitude...).
    // Utilisee par l'interface, sans dupliquer les donnees.
    public void RegisterHeroData(string heroId, HeroData data) => combat.RegisterHeroData(heroId, data);
    public HeroData GetHeroData(string heroId) => combat.GetHeroData(heroId);

    // ===================== OBJETS =====================

    public void PlaceItemOnGround(string itemId, string regionId) => loot.PlaceItemOnGround(itemId, regionId);
    public List<string> ItemsAt(string regionId) => loot.ItemsAt(regionId);
    public ActionResult PickUpItem(string heroId, string itemId) => loot.PickUpItem(heroId, itemId);

    // ===================== VICTOIRE =====================

    public void CheckVictory() => victory.CheckVictory();
}
