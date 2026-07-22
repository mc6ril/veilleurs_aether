using System.Collections.Generic;   // pour List<T> — l'équivalent de tes arrays dynamiques
using UnityEngine;                  // le namespace de base de Unity

// [CreateAssetMenu] = le petit truc magique.
// Il ajoute une entrée dans le menu clic-droit "Create" de Unity,
// pour que tu puisses générer des fiches RegionData à la souris,
// sans écrire de code. Pense à une "factory" exposée dans l'éditeur.
[CreateAssetMenu(fileName = "NewRegion", menuName = "Veilleurs/Region")]
public class RegionData : ScriptableObject
{
    // En TS tu écrirais: type: 'start' | 'ruins' | 'objective' ...
    // En C#, un enum fait exactement ça, en type-safe.
    public enum RegionType { Start, Wild, Ruins, Ally, Corrupted, Objective, Path }

    [Header("Identité")]                 // [Header] = juste un titre visuel dans l'Inspecteur
    public string id;                    // ex: "labos_dechus"
    public string displayName;           // ex: "Les Laboratoires Déchus"
    public RegionType type;

    [Header("Règles")]
    [Tooltip("Coût en Cycles d'Æther pour entrer dans cette région")]
    public int entryCost = 1;            // valeur par défaut = 1, comme en TS
    public bool isCitadelle;             // le point à défendre
    public bool isFaille;                // par où entre la Rouille

    [Header("Position sur la carte")]
    [Tooltip("Coordonnees sur l'illustration, en unites monde. " +
             "Si les deux valent 0 pour toutes les regions, le placement " +
             "automatique par forces est utilise a la place.")]
    public float mapX;
    public float mapY;

    [Tooltip("Rayon cliquable pour CETTE region, en unites monde. " +
             "0 = utilise MapView.clickRadius (le reglage par defaut).")]
    public float clickRadiusOverride;

    [Header("Liaisons du graphe")]
    // La liste des régions voisines. On les référence directement
    // par d'autres RegionData (pas par des strings) : Unity te laisse
    // glisser-déposer les assets. C'est comme importer un module,
    // mais visuellement.
    public List<RegionData> neighbors = new List<RegionData>();

    [Header("Contenu")]
    // On garde ça simple pour l'instant : des références qu'on typera
    // proprement quand on créera ItemData et CreatureData.
    // (placeholders volontaires — on itère, comme sur un vrai projet)
    public List<string> containsItemIds = new List<string>();
    public List<string> spawnCreatureIds = new List<string>();
}