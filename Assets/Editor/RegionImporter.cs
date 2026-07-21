using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;                       // dispo UNIQUEMENT dans un dossier Editor/

// ---- Classes de désérialisation ----
// JsonUtility mappe le JSON sur des classes [System.Serializable].
// C'est ton "type" côté parsing : la forme doit correspondre au JSON.
[System.Serializable]
public class RegionImportDTO
{
    public string id;
    public string displayName;
    public string type;              // on lit l'enum comme string, puis on convertit
    public int entryCost;
    public float mapX;
    public float mapY;
    public bool isCitadelle;
    public bool isFaille;
    public List<string> neighbors;
    public List<string> containsItemIds;
    public List<string> spawnCreatureIds;
    public float clickRadiusOverride;
}

[System.Serializable]
public class RegionImportWrapper
{
    // JsonUtility ne parse pas un tableau racine directement :
    // il lui faut un objet avec un champ. D'où ce wrapper { "regions": [...] }.
    public List<RegionImportDTO> regions;
}

public static class RegionImporter
{
    // Où seront créés les assets. Adapte si ton arborescence diffère.
    // IMPORTANT : dossier Resources -> chargement automatique au runtime
    // via Resources.LoadAll<RegionData>("Regions") dans GameBootstrap.
    private const string OutputFolder = "Assets/Resources/Regions";

    // [MenuItem] ajoute une commande dans la barre de menu Unity.
    // Tu lanceras l'import via : Veilleurs > Import Regions from JSON
    [MenuItem("Veilleurs/Import Regions from JSON")]
    public static void ImportRegions()
    {
        // 1) Sélectionner le fichier JSON via une boîte de dialogue
        string jsonPath = EditorUtility.OpenFilePanel("Choisir regions_import.json", Application.dataPath, "json");
        if (string.IsNullOrEmpty(jsonPath))
        {
            Debug.Log("Import annulé.");
            return;
        }

        string jsonText = File.ReadAllText(jsonPath);
        RegionImportWrapper data = JsonUtility.FromJson<RegionImportWrapper>(jsonText);

        if (data == null || data.regions == null || data.regions.Count == 0)
        {
            Debug.LogError("JSON vide ou mal formé.");
            return;
        }

        // S'assurer que le dossier de sortie existe
        EnsureFolder(OutputFolder);

        // Nettoyage : supprimer les anciennes fiches pour que l'import
        // soit idempotent (pas de cumul entre deux versions de la carte).
        string[] oldAssets = AssetDatabase.FindAssets("t:RegionData", new[] { OutputFolder });
        foreach (string guid in oldAssets)
        {
            AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
        }
        if (oldAssets.Length > 0)
            Debug.Log($"{oldAssets.Length} anciennes regions supprimees avant import.");

        // Dictionnaire id -> asset, pour retrouver les fiches en passe 2
        var created = new Dictionary<string, RegionData>();

        // ---- PASSE 1 : créer toutes les fiches (sans les voisins) ----
        foreach (var dto in data.regions)
        {
            RegionData region = ScriptableObject.CreateInstance<RegionData>();
            region.id = dto.id;
            region.displayName = dto.displayName;
            region.type = ParseType(dto.type);
            region.entryCost = dto.entryCost;
            region.mapX = dto.mapX;
            region.mapY = dto.mapY;
            region.isCitadelle = dto.isCitadelle;
            region.isFaille = dto.isFaille;
            region.clickRadiusOverride = dto.clickRadiusOverride;
            region.containsItemIds = dto.containsItemIds ?? new List<string>();
            region.spawnCreatureIds = dto.spawnCreatureIds ?? new List<string>();
            region.neighbors = new List<RegionData>(); // rempli en passe 2

            string assetPath = $"{OutputFolder}/Region_{dto.id}.asset";
            AssetDatabase.CreateAsset(region, assetPath);
            created[dto.id] = region;
        }

        // ---- PASSE 2 : câbler les voisins (résolution des références) ----
        foreach (var dto in data.regions)
        {
            RegionData region = created[dto.id];
            if (dto.neighbors == null) continue;

            foreach (string neighborId in dto.neighbors)
            {
                if (created.TryGetValue(neighborId, out RegionData neighborAsset))
                    region.neighbors.Add(neighborAsset);
                else
                    Debug.LogWarning($"Voisin '{neighborId}' introuvable pour la région '{dto.id}'.");
            }

            EditorUtility.SetDirty(region); // marquer modifié pour la sauvegarde
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"✓ Import terminé : {created.Count} régions créées et câblées dans {OutputFolder}");
    }

    // Convertit la string du JSON en valeur d'enum, avec fallback.
    private static RegionData.RegionType ParseType(string s)
    {
        if (System.Enum.TryParse(s, out RegionData.RegionType t)) return t;
        Debug.LogWarning($"Type de région inconnu : '{s}', 'Wild' utilisé par défaut.");
        return RegionData.RegionType.Wild;
    }

    // Crée récursivement les dossiers manquants (Unity exige AssetDatabase pour ça)
    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        string leaf = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }
}
