using System.Collections.Generic;
using UnityEngine;

// Fiche complete d'une Chronique : parametres, heros, creatures de
// depart, evenements, conditions de victoire.
// Generee par l'importateur JSON -- une Chronique s'ecrit en donnees,
// jamais en code.

[System.Serializable]
public class ChronicleSpawnEntry
{
    public string creatureTypeId;
    public string regionId;
}

// Point de depart specifique d'un heros pour cette chronique. Un heros
// absent de cette liste demarre a 'startRegionId' (le defaut commun).
[System.Serializable]
public class ChronicleHeroStart
{
    public string heroId;
    public string regionId;
}

[CreateAssetMenu(fileName = "NewChronicle", menuName = "Veilleurs/Chronicle")]
public class ChronicleData : ScriptableObject
{
    [Header("Identite")]
    public string id;
    public string title;
    public string subtitle;

    [Header("Carte")]
    [Tooltip("Region de depart par defaut, utilisee pour tout heros sans entree dans heroStarts")]
    public string startRegionId = "hauts_plateaux";
    public string citadelleId = "coeur_citadelle";

    [Tooltip("Points de depart specifiques : un heros liste ici ignore startRegionId")]
    public List<ChronicleHeroStart> heroStarts = new List<ChronicleHeroStart>();

    [Header("Regles")]
    public int cyclesPerDay = 6;
    public int rustStartLevel = 0;
    public int rustLossThreshold = 12;
    public int rustPerNight = 1;
    public int rustPerBreach = 1;
    public int rustPerKill = 1;

    [Header("Ouverture")]
    [Tooltip("Texte affiche a l'ouverture de la partie, avant que le joueur ne commence a jouer")]
    [TextArea] public string openingNarrative;

    [Header("Objectif")]
    [TextArea] public string startingObjective;

    [Header("Victoire")]
    [Tooltip("Cet objet doit se trouver dans cette region")]
    public string victoryItemId;
    public string victoryRegionId;
    [Tooltip("Texte affiche sur l'ecran de fin quand la Chronique est accomplie")]
    [TextArea] public string victoryNarrative;

    [Header("Contenu")]
    [Tooltip("Identifiants des Veilleurs jouables (catalogue Resources/Heroes), " +
             "dans l'ordre propose au menu.")]
    public List<string> heroIds = new List<string>();
    public List<ChronicleSpawnEntry> initialCreatures = new List<ChronicleSpawnEntry>();
    public List<ChronicleEventData> events = new List<ChronicleEventData>();
}