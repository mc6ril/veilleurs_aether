using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;

// =====================================================================
// OUTILS D'IMPORT (dossier Editor uniquement)
// Transforme des fichiers JSON en assets Unity.
// Chaque import est IDEMPOTENT : le dossier cible est nettoye avant.
// =====================================================================

// ---------- DTO de deserialisation ----------
// JsonUtility exige des classes [Serializable] dont la forme epouse
// exactement le JSON. Pas de dictionnaires, pas de tableau racine.

[System.Serializable]
public class CreatureImportDTO
{
    public string id;
    public string displayName;
    public int numDice;
    public int dieMax;
    public int attackPower;
    public int willpower;
    public int moveOrder;
    public int goldReward;
    public string description;
}

[System.Serializable]
public class CreatureImportWrapper
{
    public List<CreatureImportDTO> creatures;
}

[System.Serializable]
public class EffectDTO
{
    public string type;
    public string narrativeText;
    public string creatureTypeId;
    public string itemId;
    public string regionId;
    public string flag;
    public string ruleKey;
    public int ruleValue;
    public string objectiveText;
    public bool stationary;
}

[System.Serializable]
public class EventDTO
{
    public string id;
    public string trigger;
    public int atRustLevel;
    public string triggerRegionId;
    public string triggerCreatureTypeId;
    public string triggerItemId;
    public List<string> requiredFlags;
    public List<string> alsoRequiresFlags;
    public string requiredItemId;
    public bool once;
    public List<EffectDTO> effects;
}

// DTO du catalogue des heros (Resources/Heroes, "comme les creatures") :
// une fiche complete par Veilleur, independante des chroniques.
[System.Serializable]
public class HeroImportDTO
{
    public string id;
    public string displayName;
    public string className;
    public string range;
    public int numDice;
    public int dieMax;
    public int attackPower;       // bonus fixe ajoute au meilleur de (force d'attaque)
    public int willpower;         // volonte de depart (reserve encaissee en combat)
    public string ability;
    public string tokenColor;     // hex, ex: "#6BC7FF"
    public string description;
}

[System.Serializable]
public class HeroImportWrapper
{
    public List<HeroImportDTO> heroes;
}

[System.Serializable]
public class CreatureSpawnDTO
{
    public string creatureTypeId;
    public string regionId;
}

[System.Serializable]
public class ChronicleSettingsDTO
{
    public string startRegionId;
    public string citadelleId;
    public int cyclesPerDay;
    public int rustStartLevel;
    public int rustLossThreshold;
    public int rustPerNight;
    public int rustPerBreach;
    public int rustPerKill;
}

[System.Serializable]
public class VictoryDTO
{
    public string itemId;
    public string regionId;
    public string narrative;
}

[System.Serializable]
public class HeroStartDTO
{
    public string heroId;
    public string regionId;
}

[System.Serializable]
public class ChronicleDTO
{
    public string id;
    public string title;
    public string subtitle;
    public ChronicleSettingsDTO settings;
    public string openingNarrative;
    public string startingObjective;
    public VictoryDTO victory;
    public List<string> heroIds;
    public List<HeroStartDTO> heroStarts;
    public List<CreatureSpawnDTO> initialCreatures;
    public List<EventDTO> events;
}

[System.Serializable]
public class ChronicleWrapper
{
    public ChronicleDTO chronicle;
}

// ---------- IMPORTATEURS ----------

public static class VeilleursImporters
{
    private const string CreaturesFolder = "Assets/Resources/Creatures";
    private const string HeroesFolder = "Assets/Resources/Heroes";
    private const string ChroniclesFolder = "Assets/Resources/Chronicles";

    // Illustration complete de fiche attendue pour un heros donne :
    // Assets/Art/HeroCards/{id}.png (cadre + portrait + icones, texture
    // importee en Sprite (2D and UI)). Re-derive a chaque import pour ne
    // jamais dependre d'une assignation manuelle qui serait perdue.
    private const string HeroCardsFolder = "Assets/Art/HeroCards";

    // ===================== CREATURES =====================

    [MenuItem("Veilleurs/Import Creatures from JSON")]
    public static void ImportCreatures()
    {
        string path = EditorUtility.OpenFilePanel("Choisir creatures_import.json", Application.dataPath, "json");
        if (string.IsNullOrEmpty(path)) return;

        string json = File.ReadAllText(path);
        CreatureImportWrapper data = JsonUtility.FromJson<CreatureImportWrapper>(json);

        if (data == null || data.creatures == null || data.creatures.Count == 0)
        {
            Debug.LogError("JSON de creatures vide ou mal forme.");
            return;
        }

        EnsureFolder(CreaturesFolder);
        ClearFolder<CreatureData>(CreaturesFolder);

        foreach (var dto in data.creatures)
        {
            var c = ScriptableObject.CreateInstance<CreatureData>();
            c.id = dto.id;
            c.displayName = dto.displayName;
            c.numDice = dto.numDice;
            c.dieMax = dto.dieMax;
            c.attackPower = dto.attackPower;
            c.willpower = dto.willpower;
            c.moveOrder = dto.moveOrder;
            c.goldReward = dto.goldReward;
            c.description = dto.description;

            AssetDatabase.CreateAsset(c, $"{CreaturesFolder}/Creature_{dto.id}.asset");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"OK : {data.creatures.Count} creatures importees dans {CreaturesFolder}");
    }

    // ===================== HEROS =====================

    [MenuItem("Veilleurs/Import Heroes from JSON")]
    public static void ImportHeroes()
    {
        string path = EditorUtility.OpenFilePanel("Choisir heroes_import.json", Application.dataPath, "json");
        if (string.IsNullOrEmpty(path)) return;

        string json = File.ReadAllText(path);
        HeroImportWrapper data = JsonUtility.FromJson<HeroImportWrapper>(json);

        if (data == null || data.heroes == null || data.heroes.Count == 0)
        {
            Debug.LogError("JSON de heros vide ou mal forme.");
            return;
        }

        EnsureFolder(HeroesFolder);
        ClearFolder<HeroData>(HeroesFolder);

        foreach (var dto in data.heroes)
        {
            var h = ScriptableObject.CreateInstance<HeroData>();
            h.id = dto.id;
            h.displayName = dto.displayName;
            h.className = dto.className;
            h.range = ParseRange(dto.range);
            h.numDice = dto.numDice;
            h.dieMax = dto.dieMax;
            h.attackPower = dto.attackPower;
            h.startingWillpower = dto.willpower;
            h.ability = ParseAbility(dto.ability);
            h.tokenColor = ParseColor(dto.tokenColor);
            h.description = dto.description;
            h.avatar = LoadHeroCardArt(dto.id);

            AssetDatabase.CreateAsset(h, $"{HeroesFolder}/Hero_{dto.id}.asset");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"OK : {data.heroes.Count} heros importes dans {HeroesFolder}");
    }

    // ===================== CHRONIQUES =====================

    [MenuItem("Veilleurs/Import Chronicle from JSON")]
    public static void ImportChronicle()
    {
        string path = EditorUtility.OpenFilePanel("Choisir chronique_XX.json", Application.dataPath, "json");
        if (string.IsNullOrEmpty(path)) return;

        string json = File.ReadAllText(path);
        ChronicleWrapper wrapper = JsonUtility.FromJson<ChronicleWrapper>(json);

        if (wrapper == null || wrapper.chronicle == null)
        {
            Debug.LogError("JSON de chronique vide ou mal forme.");
            return;
        }

        ChronicleDTO dto = wrapper.chronicle;
        EnsureFolder(ChroniclesFolder);

        // L'asset de Chronique va DIRECTEMENT dans Resources/Chronicles/
        // (Resources.LoadAll ne descend pas fiablement dans les sous-dossiers).
        // Les evenements vont dans un sous-dossier dedie.
        string eventsFolder = $"{ChroniclesFolder}/{dto.id}_events";
        EnsureFolder(eventsFolder);
        ClearFolder<ChronicleEventData>(eventsFolder);

        // Supprimer l'ancienne version de cette chronique si elle existe
        string chroniclePath = $"{ChroniclesFolder}/{dto.id}.asset";
        if (AssetDatabase.LoadAssetAtPath<ChronicleData>(chroniclePath) != null)
            AssetDatabase.DeleteAsset(chroniclePath);

        // --- L'asset principal de la Chronique ---
        var chronicle = ScriptableObject.CreateInstance<ChronicleData>();
        chronicle.id = dto.id;
        chronicle.title = dto.title;
        chronicle.subtitle = dto.subtitle;
        chronicle.openingNarrative = dto.openingNarrative;
        chronicle.startingObjective = dto.startingObjective;

        if (dto.settings != null)
        {
            chronicle.startRegionId = dto.settings.startRegionId;
            chronicle.citadelleId = dto.settings.citadelleId;
            chronicle.cyclesPerDay = dto.settings.cyclesPerDay;
            chronicle.rustStartLevel = dto.settings.rustStartLevel;
            chronicle.rustLossThreshold = dto.settings.rustLossThreshold;
            chronicle.rustPerNight = dto.settings.rustPerNight;
            chronicle.rustPerBreach = dto.settings.rustPerBreach;
            chronicle.rustPerKill = dto.settings.rustPerKill;
        }

        if (dto.victory != null)
        {
            chronicle.victoryItemId = dto.victory.itemId;
            chronicle.victoryRegionId = dto.victory.regionId;
            chronicle.victoryNarrative = dto.victory.narrative;
        }

        // --- Les heros : simples references au catalogue (Resources/Heroes) ---
        chronicle.heroIds = dto.heroIds ?? new List<string>();

        // --- Points de depart specifiques (optionnel, sinon startRegionId) ---
        chronicle.heroStarts = new List<ChronicleHeroStart>();
        if (dto.heroStarts != null)
        {
            foreach (var s in dto.heroStarts)
            {
                chronicle.heroStarts.Add(new ChronicleHeroStart
                {
                    heroId = s.heroId,
                    regionId = s.regionId
                });
            }
        }

        // --- Les creatures presentes au depart ---
        chronicle.initialCreatures = new List<ChronicleSpawnEntry>();
        if (dto.initialCreatures != null)
        {
            foreach (var s in dto.initialCreatures)
            {
                chronicle.initialCreatures.Add(new ChronicleSpawnEntry
                {
                    creatureTypeId = s.creatureTypeId,
                    regionId = s.regionId
                });
            }
        }

        // --- Les evenements D'ABORD ---
        // Important : AssetDatabase.CreateAsset invalide la reference C#
        // passee en parametre. On cree donc les evenements avant la
        // Chronique, et la Chronique en dernier avec ses liens deja prets.
        var eventAssets = new List<ChronicleEventData>();
        if (dto.events != null)
        {
            foreach (var e in dto.events)
            {
                var evt = ScriptableObject.CreateInstance<ChronicleEventData>();
                evt.id = e.id;
                evt.trigger = ParseTrigger(e.trigger);
                evt.atRustLevel = e.atRustLevel;
                evt.triggerRegionId = e.triggerRegionId;
                evt.triggerCreatureTypeId = e.triggerCreatureTypeId;
                evt.triggerItemId = e.triggerItemId;
                evt.requiredFlags = e.requiredFlags ?? new List<string>();
                evt.alsoRequiresFlags = e.alsoRequiresFlags ?? new List<string>();
                evt.requiredItemId = e.requiredItemId;
                evt.once = e.once;
                evt.effects = new List<ChronicleEffect>();

                if (e.effects != null)
                {
                    foreach (var ef in e.effects)
                    {
                        evt.effects.Add(new ChronicleEffect
                        {
                            type = ParseEffect(ef.type),
                            narrativeText = ef.narrativeText,
                            creatureTypeId = ef.creatureTypeId,
                            itemId = ef.itemId,
                            regionId = ef.regionId,
                            flag = ef.flag,
                            ruleKey = ef.ruleKey,
                            ruleValue = ef.ruleValue,
                            objectiveText = ef.objectiveText,
                            stationary = ef.stationary
                        });
                    }
                }

                string evtPath = $"{eventsFolder}/Event_{e.id}.asset";
                AssetDatabase.CreateAsset(evt, evtPath);

                // On recharge depuis le disque : la reference est alors
                // celle de l'asset persiste, valide et serialisable.
                var saved = AssetDatabase.LoadAssetAtPath<ChronicleEventData>(evtPath);
                if (saved != null) eventAssets.Add(saved);
            }
        }

        // --- La Chronique EN DERNIER, avec ses evenements deja lies ---
        chronicle.events = eventAssets;
        AssetDatabase.CreateAsset(chronicle, chroniclePath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"OK : Chronique '{dto.title}' importee ({eventAssets.Count} evenements)\n  asset : {chroniclePath}\n  evenements : {eventsFolder}");
    }


    // ===================== DIAGNOSTIC =====================

    // Inspecte ce qui existe reellement sur le disque.
    // Utile quand le jeu dit "aucune donnee trouvee".
    [MenuItem("Veilleurs/Diagnostic des donnees")]
    public static void Diagnose()
    {
        Debug.Log("========== DIAGNOSTIC DES DONNEES ==========");

        CheckFolder("Assets/Resources");
        CheckFolder("Assets/Resources/Regions");
        CheckFolder("Assets/Resources/Creatures");
        CheckFolder("Assets/Resources/Heroes");
        CheckFolder("Assets/Resources/Chronicles");

        CountAssets<RegionData>("RegionData");
        CountAssets<CreatureData>("CreatureData");
        CountAssets<HeroData>("HeroData");
        CountAssets<ChronicleData>("ChronicleData");
        CountAssets<ChronicleEventData>("ChronicleEventData");

        // Un .asset dont le lien vers son script est casse (m_Script:
        // {fileID: 0}) devient invisible pour AssetDatabase.FindAssets et
        // Resources.LoadAll<T> : il n'apparait dans AUCUN des comptages
        // ci-dessus, ce qui rend le probleme invisible sans ce controle
        // explicite (source du bug "Aucune chronique dans Resources/...").
        CheckBrokenScriptLinks("Assets/Resources/Chronicles");

        // Detail des chroniques trouvees
        string[] guids = AssetDatabase.FindAssets("t:ChronicleData");
        foreach (string g in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            var c = AssetDatabase.LoadAssetAtPath<ChronicleData>(path);
            if (c == null) continue;

            int linked = c.events != null ? c.events.Count(e => e != null) : 0;
            int total = c.events != null ? c.events.Count : 0;

            Debug.Log($"  CHRONIQUE '{c.id}' -- \"{c.title}\"\n" +
                      $"    chemin : {path}\n" +
                      $"    evenements lies : {linked}/{total}\n" +
                      $"    heros : {(c.heroIds != null ? c.heroIds.Count : 0)}\n" +
                      $"    victoire : {c.victoryItemId} -> {c.victoryRegionId}");
        }

        Debug.Log("============================================");
    }

    private static void CheckFolder(string path)
    {
        bool ok = AssetDatabase.IsValidFolder(path);
        Debug.Log($"  {(ok ? "OK  " : "MANQUANT")} : {path}");
    }

    // Un .asset dont le lien vers son script est casse ne peut pas etre
    // charge du tout (AssetDatabase.LoadAssetAtPath renvoie null), donc il
    // n'apparait ni dans les comptages t:XXX ni dans Resources.LoadAll.
    // Seule une lecture directe du fichier le detecte.
    private static void CheckBrokenScriptLinks(string folder)
    {
        if (!AssetDatabase.IsValidFolder(folder)) return;

        string[] guids = AssetDatabase.FindAssets("", new[] { folder });
        var broken = new List<string>();

        foreach (string g in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            if (!path.EndsWith(".asset")) continue;

            if (AssetDatabase.LoadAssetAtPath<Object>(path) == null)
                broken.Add(path);
        }

        if (broken.Count > 0)
        {
            Debug.LogError(
                $"LIEN DE SCRIPT CASSE sur {broken.Count} asset(s) dans {folder} -- " +
                "invisibles pour Resources.LoadAll (m_Script invalide dans le .asset, " +
                "probablement cree/edite hors de l'importateur Unity) :\n  " +
                string.Join("\n  ", broken));
        }
    }

    private static void CountAssets<T>(string label) where T : Object
    {
        string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
        Debug.Log($"  {guids.Length} asset(s) de type {label}");
    }

    // ---------- Utilitaires ----------

    private static CombatRange ParseRange(string s)
    {
        return System.Enum.TryParse(s, out CombatRange r) ? r : CombatRange.Melee;
    }

    private static HeroAbility ParseAbility(string s)
    {
        if (string.IsNullOrEmpty(s)) return HeroAbility.None;
        if (System.Enum.TryParse(s, out HeroAbility a)) return a;
        Debug.LogWarning($"Aptitude inconnue : '{s}', 'None' utilisee par defaut.");
        return HeroAbility.None;
    }

    private static Sprite LoadHeroCardArt(string heroId)
    {
        string path = $"{HeroCardsFolder}/{heroId}.png";
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
            Debug.LogWarning($"Illustration de fiche introuvable pour '{heroId}' : {path} (texture attendue en Sprite (2D and UI)).");
        return sprite;
    }

    private static Color ParseColor(string hex)
    {
        if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out Color c)) return c;
        Debug.LogWarning($"Couleur de pion invalide : '{hex}', gris par defaut.");
        return new Color(0.55f, 0.6f, 0.7f);
    }

    private static TriggerType ParseTrigger(string s)
    {
        if (System.Enum.TryParse(s, out TriggerType t)) return t;
        Debug.LogWarning($"Declencheur inconnu : '{s}', RustLevel par defaut.");
        return TriggerType.RustLevel;
    }

    private static EffectType ParseEffect(string s)
    {
        if (System.Enum.TryParse(s, out EffectType t)) return t;
        Debug.LogWarning($"Effet inconnu : '{s}', ShowNarrative par defaut.");
        return EffectType.ShowNarrative;
    }

    private static void ClearFolder<T>(string folder) where T : Object
    {
        string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder });
        foreach (string g in guids)
            AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(g));
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        string leaf = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }
}