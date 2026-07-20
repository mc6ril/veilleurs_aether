using UnityEngine;

// Fiche de reference d'un heros (donnees de design, immuables en partie).
// A ne pas confondre avec HeroState, qui porte l'etat courant.
[CreateAssetMenu(fileName = "NewHero", menuName = "Veilleurs/Hero")]
public class HeroData : ScriptableObject
{
    [Header("Identite")]
    public string id;                    // ex: "hero_lame"
    public string displayName;           // ex: "La Lame"
    public string className;             // ex: "Guerriere"

    [Header("Combat")]
    [Tooltip("Melee = encaisse les degats en premier. Ranged = protege tant qu'un melee tient.")]
    public CombatRange range = CombatRange.Melee;

    [Tooltip("Nombre de des lances par round")]
    public int numDice = 2;

    [Tooltip("Faces du de (6 = d6)")]
    public int dieMax = 6;

    [Header("Ressources")]
    [Tooltip("Points de volonte de depart")]
    public int startingWillpower = 7;

    [Tooltip("Cycles d'Aether par jour")]
    public int cyclesPerDay = 6;

    [Header("Depart")]
    public string startRegionId = "hauts_plateaux";

    [TextArea]
    public string description;
}