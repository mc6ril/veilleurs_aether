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

    [Tooltip("Force d'attaque : bonus fixe ajoute au meilleur de lance " +
             "(ex: de a 6 + 2 de force = 8 degats). Ne pas confondre avec " +
             "la volonte ci-dessous, qui encaisse les degats.")]
    public int attackPower = 2;

    [Header("Ressources")]
    [Tooltip("Points de volonte de depart")]
    public int startingWillpower = 7;

    [Tooltip("Cycles d'Aether par jour")]
    public int cyclesPerDay = 6;

    [Header("Aptitude")]
    [Tooltip("La caracteristique distinctive de ce Veilleur (regle de combat)")]
    public HeroAbility ability = HeroAbility.None;

    [Header("Presentation")]
    [Tooltip("Couleur du pion sur la carte et de la fiche dans l'interface")]
    public Color tokenColor = new Color(0.55f, 0.6f, 0.7f);

    [Tooltip("Illustration complete de la fiche du heros (cadre + portrait + icones), une image par Veilleur. Chargee automatiquement depuis Assets/Art/HeroCards/{id}.png a l'import.")]
    public Sprite avatar;

    [TextArea]
    public string description;
}