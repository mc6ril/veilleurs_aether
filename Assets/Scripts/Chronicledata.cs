using System.Collections.Generic;
using UnityEngine;

// Fiche complete d'une Chronique : parametres, heros, creatures de
// depart, evenements, conditions de victoire.
// Generee par l'importateur JSON -- une Chronique s'ecrit en donnees,
// jamais en code.

[System.Serializable]
public class ChronicleHeroEntry
{
    public string id;
    public string displayName;
    public CombatRange range = CombatRange.Melee;
    public int numDice = 2;
    public int dieMax = 6;
    public int willpower = 7;
}

[System.Serializable]
public class ChronicleSpawnEntry
{
    public string creatureTypeId;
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
    public string startRegionId = "hauts_plateaux";
    public string citadelleId = "coeur_citadelle";

    [Header("Regles")]
    public int cyclesPerDay = 6;
    public int bonusCyclesPerDay = 3;
    public int rustStartLevel = 0;
    public int rustLossThreshold = 12;
    public int rustPerNight = 1;
    public int rustPerBreach = 1;
    public int rustPerKill = 1;

    [Header("Objectif")]
    [TextArea] public string startingObjective;

    [Header("Victoire")]
    [Tooltip("Cet objet doit se trouver dans cette region")]
    public string victoryItemId;
    public string victoryRegionId;

    [Header("Contenu")]
    public List<ChronicleHeroEntry> heroes = new List<ChronicleHeroEntry>();
    public List<ChronicleSpawnEntry> initialCreatures = new List<ChronicleSpawnEntry>();
    public List<ChronicleEventData> events = new List<ChronicleEventData>();
}