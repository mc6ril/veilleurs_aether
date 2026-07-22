using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// =====================================================================
// MOTEUR D'EVENEMENTS SCENARISES
// Trois familles de declencheurs :
//   - RustLevel        : la piste narrative atteint une position
//   - EnterRegion      : un heros entre dans une region
//   - CreatureKilled   : une creature d'un type donne est vaincue
//   - FlagsSet         : tous les drapeaux listes sont poses (cascade)
//
// Tout est declare en DONNEES : ecrire une Chronique ne demande
// aucune ligne de code.
// =====================================================================

public enum TriggerType
{
    RustLevel,
    EnterRegion,
    CreatureKilled,
    FlagsSet,
    ItemPickedUp
}

public enum EffectType
{
    ShowNarrative,     // afficher un texte
    SpawnCreature,     // faire apparaitre une creature
    PlaceItem,         // deposer un objet dans une region
    GiveItem,          // donner un objet au heros declencheur
    SetFlag,           // poser un drapeau de progression
    RevealRegion,      // debloquer une zone
    ModifyRule,        // changer une valeur de regle
    SetObjective,      // definir l'objectif affiche au joueur
    WinChronicle,      // VICTOIRE
    RemoveCreaturesOfType, // fait disparaitre toutes les creatures vivantes d'un type
    RemoveItem         // retire un objet de l'inventaire du heros declencheur (symetrique de GiveItem)
}

[System.Serializable]
public class ChronicleEffect
{
    public EffectType type;

    [TextArea] public string narrativeText;

    public string creatureTypeId;
    public string itemId;
    public string regionId;
    public string flag;

    [Tooltip("SpawnCreature : si coche, cette instance ne se deplace jamais la nuit " +
             "(specifique a cette Chronique, ex : une gardienne postee devant un objet)")]
    public bool stationary;

    public string ruleKey;
    public int ruleValue;

    [Tooltip("SetObjective : le texte d'objectif affiche au joueur")]
    [TextArea] public string objectiveText;
}

[CreateAssetMenu(fileName = "NewChronicleEvent", menuName = "Veilleurs/Chronicle Event")]
public class ChronicleEventData : ScriptableObject
{
    [Header("Identite")]
    public string id;

    [Header("Declencheur")]
    public TriggerType trigger;

    [Tooltip("RustLevel : position sur la piste")]
    public int atRustLevel = 1;

    [Tooltip("EnterRegion : quelle region")]
    public string triggerRegionId;

    [Tooltip("CreatureKilled : quel type de creature")]
    public string triggerCreatureTypeId;

    [Tooltip("FlagsSet : tous ces drapeaux doivent etre poses")]
    public List<string> requiredFlags = new List<string>();

    [Tooltip("ItemPickedUp : quel objet doit etre ramasse au sol")]
    public string triggerItemId;

    [Header("Conditions supplementaires (optionnel)")]
    [Tooltip("Ces drapeaux doivent aussi etre poses pour que l'evenement se declenche")]
    public List<string> alsoRequiresFlags = new List<string>();

    [Tooltip("EnterRegion : le heros declencheur doit porter cet objet dans son inventaire (optionnel)")]
    public string requiredItemId;

    [Header("Effets")]
    public List<ChronicleEffect> effects = new List<ChronicleEffect>();

    [Tooltip("Ne se declenche qu'une seule fois")]
    public bool once = true;
}

// --- Le moteur, en C# pur ---
public class ChronicleEventEngine
{
    private List<ChronicleEventData> events;
    private HashSet<string> firedEventIds = new HashSet<string>();
    private int spawnCounter;

    public HashSet<string> flags = new HashSet<string>();
    public HashSet<string> revealedRegions = new HashSet<string>();
    public Dictionary<string, int> ruleOverrides = new Dictionary<string, int>();
    public List<string> pendingNarratives = new List<string>();
    public bool chronicleWon;

    // Objectif courant, affiche dans l'interface. Mis a jour par les
    // effets SetObjective au fil du scenario.
    public string currentObjective = "";

    // Texte affiche sur l'ecran de fin en cas de victoire (vient de ChronicleData.victoryNarrative)
    public string victoryNarrative = "";

    // Texte affiche a l'ouverture de la partie (vient de ChronicleData.openingNarrative)
    public string openingNarrative = "";

    // Titre de la Chronique (vient de ChronicleData.title), affiche sur l'ecran d'ouverture
    public string chronicleTitle = "";

    private TurnController turns;

    // Fabrique injectee : le moteur ne connait pas les stats des creatures.
    // 3e parametre : stationary (specifique a l'instance, voir ChronicleEffect.stationary)
    public System.Func<string, string, bool, CreatureState> creatureFactory;

    public ChronicleEventEngine(List<ChronicleEventData> events, TurnController turns)
    {
        this.events = events ?? new List<ChronicleEventData>();
        this.turns = turns;
    }

    // ---------- POINTS D'ENTREE ----------

    public List<string> OnRustStep(int newRustLevel)
    {
        return Evaluate(e => e.trigger == TriggerType.RustLevel && e.atRustLevel == newRustLevel, null);
    }

    public List<string> OnHeroEnterRegion(string heroId, string regionId)
    {
        return Evaluate(
            e => e.trigger == TriggerType.EnterRegion
                 && e.triggerRegionId == regionId
                 && (string.IsNullOrEmpty(e.requiredItemId) || HeroHasItem(heroId, e.requiredItemId)),
            heroId);
    }

    public List<string> OnCreatureKilled(string creatureTypeId, string regionId)
    {
        return Evaluate(
            e => e.trigger == TriggerType.CreatureKilled && e.triggerCreatureTypeId == creatureTypeId,
            null, regionId);
    }

    public List<string> OnItemPickedUp(string itemId, string heroId)
    {
        return Evaluate(
            e => e.trigger == TriggerType.ItemPickedUp && e.triggerItemId == itemId,
            heroId);
    }

    private bool HeroHasItem(string heroId, string itemId)
    {
        HeroState h = turns?.state.GetHero(heroId);
        return h != null && h.inventory.Contains(itemId);
    }

    // ---------- MOTEUR ----------

    // Evalue les evenements correspondants, puis re-scanne en boucle
    // pour gerer les CASCADES (un flag pose peut declencher un autre
    // evenement de type FlagsSet).
    private List<string> Evaluate(System.Func<ChronicleEventData, bool> match,
                                  string triggeringHeroId,
                                  string contextRegionId = null)
    {
        var messages = new List<string>();

        // 1) evenements directement declenches
        FireMatching(match, triggeringHeroId, contextRegionId, messages);

        // 2) cascades : les FlagsSet dont toutes les conditions sont remplies
        bool changed = true;
        int guard = 0;
        while (changed && guard++ < 20)
        {
            changed = FireMatching(
                e => e.trigger == TriggerType.FlagsSet
                     && e.requiredFlags.Count > 0
                     && e.requiredFlags.All(f => flags.Contains(f)),
                triggeringHeroId, contextRegionId, messages);
        }

        return messages;
    }

    private bool FireMatching(System.Func<ChronicleEventData, bool> match,
                              string heroId, string contextRegionId,
                              List<string> messages)
    {
        bool any = false;

        var due = events.Where(e => e != null
                                 && match(e)
                                 && !(e.once && firedEventIds.Contains(e.id))
                                 && e.alsoRequiresFlags.All(f => flags.Contains(f)))
                        .ToList();

        foreach (var evt in due)
        {
            firedEventIds.Add(evt.id);
            any = true;
            messages.Add($"[EVENEMENT] {evt.id}");

            foreach (var eff in evt.effects)
                messages.AddRange(ApplyEffect(eff, heroId, contextRegionId));
        }

        return any;
    }

    private List<string> ApplyEffect(ChronicleEffect eff, string heroId, string contextRegionId)
    {
        var msgs = new List<string>();

        switch (eff.type)
        {
            case EffectType.ShowNarrative:
                pendingNarratives.Add(eff.narrativeText);
                msgs.Add($"  \" {eff.narrativeText} \"");
                break;

            case EffectType.SpawnCreature:
                if (creatureFactory != null && turns != null)
                {
                    spawnCounter++;
                    CreatureState c = creatureFactory(eff.creatureTypeId, eff.regionId, eff.stationary);
                    if (c != null)
                    {
                        c.instanceId = $"{eff.creatureTypeId}_evt{spawnCounter}";
                        turns.creatures.Add(c);
                        msgs.Add($"  + {c.displayName} apparait en {eff.regionId}");
                    }
                }
                break;

            case EffectType.PlaceItem:
            {
                // Si aucune region precisee, on utilise celle du contexte
                string target = string.IsNullOrEmpty(eff.regionId) ? contextRegionId : eff.regionId;
                if (turns != null && !string.IsNullOrEmpty(target))
                {
                    turns.PlaceItemOnGround(eff.itemId, target);
                    msgs.Add($"  {eff.itemId} apparait en {target}");
                }
                break;
            }

            case EffectType.GiveItem:
                if (turns != null && !string.IsNullOrEmpty(heroId))
                {
                    HeroState h = turns.state.GetHero(heroId);
                    if (h != null)
                    {
                        h.inventory.Add(eff.itemId);
                        msgs.Add($"  {heroId} obtient {eff.itemId}");
                    }
                }
                break;

            case EffectType.SetFlag:
                flags.Add(eff.flag);
                msgs.Add($"  progression : {eff.flag}");
                break;

            case EffectType.RevealRegion:
                revealedRegions.Add(eff.regionId);
                msgs.Add($"  {eff.regionId} est revelee");
                break;

            case EffectType.ModifyRule:
                ruleOverrides[eff.ruleKey] = eff.ruleValue;
                ApplyRuleOverride(eff.ruleKey, eff.ruleValue);
                msgs.Add($"  regle '{eff.ruleKey}' = {eff.ruleValue}");
                break;

            case EffectType.SetObjective:
                currentObjective = eff.objectiveText;
                msgs.Add($"  nouvel objectif : {eff.objectiveText}");
                break;

            case EffectType.WinChronicle:
                chronicleWon = true;
                msgs.Add("  *** CHRONIQUE ACCOMPLIE ***");
                break;

            case EffectType.RemoveCreaturesOfType:
                if (turns != null)
                {
                    var toRemove = turns.creatures.Where(c => c.typeId == eff.creatureTypeId).ToList();
                    foreach (var c in toRemove) turns.creatures.Remove(c);
                    if (toRemove.Count > 0)
                        msgs.Add($"  {toRemove.Count} creature(s) de type '{eff.creatureTypeId}' bannie(s)");
                }
                break;

            case EffectType.RemoveItem:
                if (turns != null && !string.IsNullOrEmpty(heroId))
                {
                    HeroState h = turns.state.GetHero(heroId);
                    if (h != null && h.inventory.Remove(eff.itemId))
                        msgs.Add($"  {heroId} depose {eff.itemId}");
                }
                break;
        }

        return msgs;
    }

    private void ApplyRuleOverride(string key, int value)
    {
        if (turns == null) return;
        switch (key)
        {
            case "cyclesPerDay":      turns.cyclesPerDay = value; break;
            case "rustPerNight":      turns.rustPerNight = value; break;
            case "rustPerBreach":     turns.rustPerBreach = value; break;
            case "rustPerKill":       turns.rustPerKill = value; break;
        }
    }

    public bool HasFired(string eventId) => firedEventIds.Contains(eventId);

    // Un evenement non encore declenche attend-il a cette position
    // de la piste de Rouille ? (pour l'affichage de la jauge)
    public bool HasRustEventAt(int rustLevel)
    {
        return events.Any(e => e != null
                            && e.trigger == TriggerType.RustLevel
                            && e.atRustLevel == rustLevel
                            && !firedEventIds.Contains(e.id));
    }
}