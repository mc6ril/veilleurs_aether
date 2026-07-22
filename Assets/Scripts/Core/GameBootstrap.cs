using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// Point d'entree du jeu.
// Charge TOUT depuis les assets (Resources) : regions, creatures,
// chronique. Aucune donnee de jeu n'est ecrite en dur ici.
public class GameBootstrap : MonoBehaviour
{
    [Header("Chargement")]
    public string regionsPath = "Regions";
    public string creaturesPath = "Creatures";
    public string heroesPath = "Heroes";
    [Tooltip("Identifiant de la chronique a jouer, ex: chronique_01")]
    public string chronicleId = "chronique_01";

    [Header("Mode de jeu")]
    public bool interactiveMode = true;

    [Tooltip("Ids des heros a jouer, choisis au menu. Vide = tous ceux de la chronique.")]
    public List<string> selectedHeroIds = new List<string>();

    [Header("Reproductibilite")]
    [Tooltip("Graine des des : une meme graine rejoue la meme partie. 0 = aleatoire")]
    public int diceSeed = 12345;

    [Header("Debug (lecture seule)")]
    public int loadedRegionCount;
    public int loadedCreatureCount;
    public int loadedHeroCount;
    public string loadedChronicleTitle;

    private GameState game;
    private TurnController turns;

    private RegionData[] regionAssets;
    private Dictionary<string, CreatureData> creatureTypes = new Dictionary<string, CreatureData>();
    private Dictionary<string, HeroData> heroTypes = new Dictionary<string, HeroData>();
    private ChronicleData chronicle;

    void Start()
    {
        if (!LoadAllData()) return;
        BuildGame();

        if (interactiveMode) StartInteractiveGame();
        else PlayScriptedGame();
    }

    // ===================== CHARGEMENT =====================

    private bool LoadAllData()
    {
        // --- Regions ---
        regionAssets = Resources.LoadAll<RegionData>(regionsPath);
        loadedRegionCount = regionAssets.Length;
        if (regionAssets.Length == 0)
        {
            Debug.LogError($"Aucune RegionData dans Resources/{regionsPath}. " +
                           "Lance : Veilleurs > Import Regions from JSON");
            return false;
        }

        // --- Creatures ---
        CreatureData[] creatures = Resources.LoadAll<CreatureData>(creaturesPath);
        creatureTypes = creatures
            .Where(c => c != null && !string.IsNullOrEmpty(c.id))
            .ToDictionary(c => c.id, c => c);
        loadedCreatureCount = creatureTypes.Count;

        if (creatureTypes.Count == 0)
            Debug.LogWarning($"Aucune CreatureData dans Resources/{creaturesPath}. " +
                             "Lance : Veilleurs > Import Creatures from JSON");

        // --- Heros ---
        HeroData[] heroAssets = Resources.LoadAll<HeroData>(heroesPath);
        heroTypes = heroAssets
            .Where(h => h != null && !string.IsNullOrEmpty(h.id))
            .ToDictionary(h => h.id, h => h);
        loadedHeroCount = heroTypes.Count;

        if (heroTypes.Count == 0)
            Debug.LogWarning($"Aucune HeroData dans Resources/{heroesPath}. " +
                             "Lance : Veilleurs > Import Heroes from JSON");

        // --- Chronique ---
        // Chargement direct par chemin exact : le plus fiable.
        // L'importateur range l'asset a Resources/Chronicles/<id>.asset
        string path = $"Chronicles/{chronicleId}";
        chronicle = Resources.Load<ChronicleData>(path);

        // Repli : balayer le dossier si le chemin direct echoue
        if (chronicle == null)
        {
            ChronicleData[] all = Resources.LoadAll<ChronicleData>("Chronicles");
            chronicle = all.FirstOrDefault(c => c != null && c.id == chronicleId);

            if (chronicle == null && all.Length > 0)
            {
                string dispo = string.Join(", ", all.Where(c => c != null).Select(c => $"'{c.id}'"));
                Debug.LogError($"Chronique '{chronicleId}' introuvable. Disponibles : {dispo}");
                return false;
            }
        }

        if (chronicle == null)
        {
            Debug.LogError(
                $"Aucune chronique chargee depuis Resources/{path}.\n" +
                "Lance : Veilleurs > Diagnostic des donnees pour voir ce qui existe, " +
                "puis Veilleurs > Import Chronicle from JSON si besoin.");
            return false;
        }

        // Verification : les evenements sont des assets separes, lies
        // par reference. Si le lien a saute, la chronique sera muette.
        int validEvents = chronicle.events.Count(e => e != null);
        if (validEvents < chronicle.events.Count)
            Debug.LogWarning($"{chronicle.events.Count - validEvents} evenement(s) non lie(s) " +
                             "dans la chronique -- reimporte le JSON.");

        Debug.Log($"Charge : {loadedRegionCount} regions, {loadedCreatureCount} types de creatures, " +
                  $"{loadedHeroCount} heros, chronique \"{chronicle.title}\" ({validEvents} evenements).");
        return true;
    }

    // ===================== CONSTRUCTION =====================

    private void BuildGame()
    {
        // --- Adaptateur : assets -> graphe pur ---
        var regionInfos = new Dictionary<string, GameState.RegionInfo>();
        foreach (RegionData a in regionAssets)
        {
            if (a == null || string.IsNullOrEmpty(a.id)) continue;

            var info = new GameState.RegionInfo
            {
                entryCost = a.entryCost,
                neighbors = new HashSet<string>()
            };
            foreach (RegionData n in a.neighbors)
                if (n != null) info.neighbors.Add(n.id);

            regionInfos[a.id] = info;
        }

        game = new GameState(regionInfos, chronicle.rustStartLevel, chronicle.rustLossThreshold);

        // --- Le controleur de tour, parametre par la Chronique ---
        turns = new TurnController(game, game.GetAdjacency(), chronicle.citadelleId)
        {
            cyclesPerDay = chronicle.cyclesPerDay,
            rustPerNight = chronicle.rustPerNight,
            rustPerBreach = chronicle.rustPerBreach,
            rustPerKill = chronicle.rustPerKill,
            victoryItemId = chronicle.victoryItemId,
            victoryRegionId = chronicle.victoryRegionId
        };

        turns.SetDiceRoller(diceSeed == 0
            ? new SystemDiceRoller()
            : new SystemDiceRoller(diceSeed));

        // --- Les heros, references par id depuis la Chronique, fiches
        // completes lues dans le catalogue (Resources/Heroes) ---
        // selectedHeroIds permet de ne jouer qu'un sous-ensemble des heros
        // proposes par la chronique (choix des heros au menu). On garde
        // l'ordre de la chronique, pas celui du clic dans le menu.
        IEnumerable<string> activeHeroIds = selectedHeroIds != null && selectedHeroIds.Count > 0
            ? chronicle.heroIds.Where(id => selectedHeroIds.Contains(id))
            : chronicle.heroIds;

        foreach (string heroId in activeHeroIds)
        {
            if (!heroTypes.TryGetValue(heroId, out HeroData data))
            {
                Debug.LogWarning($"Heros inconnu : '{heroId}'.");
                continue;
            }

            game.AddHero(new HeroState(data.id, StartRegionFor(data.id), chronicle.cyclesPerDay, data.startingWillpower));
            turns.RegisterHeroData(data.id, data);
        }

        // --- Le moteur d'evenements, alimente par la Chronique ---
        turns.eventEngine = new ChronicleEventEngine(chronicle.events, turns)
        {
            creatureFactory = MakeCreature,
            currentObjective = chronicle.startingObjective,
            victoryNarrative = chronicle.victoryNarrative,
            openingNarrative = chronicle.openingNarrative,
            chronicleTitle = chronicle.title
        };

        // --- Les creatures presentes au depart ---
        int counter = 0;
        foreach (var spawn in chronicle.initialCreatures)
        {
            CreatureState c = MakeCreature(spawn.creatureTypeId, spawn.regionId);
            if (c == null) continue;
            c.instanceId = $"{spawn.creatureTypeId}_{++counter}";
            turns.creatures.Add(c);
        }

        Debug.Log($"Partie prete : {game.heroes.Count} heros, {turns.creatures.Count} creatures, " +
                  $"{chronicle.events.Count} evenements.");
    }

    // Region de depart d'un heros : celle de heroStarts si la chronique en
    // definit une pour lui, sinon le defaut commun (startRegionId).
    private string StartRegionFor(string heroId)
    {
        var over = chronicle.heroStarts?.FirstOrDefault(s => s.heroId == heroId);
        if (over != null && !string.IsNullOrEmpty(over.regionId)) return over.regionId;

        return string.IsNullOrEmpty(chronicle.startRegionId) ? "hauts_plateaux" : chronicle.startRegionId;
    }

    // Fabrique de creatures : lit les stats depuis les assets CreatureData.
    // 'stationary' est propre a cette instance (impose par la Chronique via
    // l'effet SpawnCreature), pas a l'espece de creature.
    private CreatureState MakeCreature(string typeId, string regionId, bool stationary = false)
    {
        if (!creatureTypes.TryGetValue(typeId, out CreatureData data))
        {
            Debug.LogWarning($"Type de creature inconnu : '{typeId}'.");
            return null;
        }

        return new CreatureState
        {
            typeId = data.id,
            displayName = data.displayName,
            currentRegionId = regionId,
            moveOrder = data.moveOrder,
            willpower = data.willpower,
            maxWillpower = data.willpower,
            numDice = data.numDice,
            dieMax = data.dieMax,
            attackPower = data.attackPower,
            stationary = stationary
        };
    }

    // ===================== MODES =====================

    [Header("Interface")]
    [Tooltip("Optionnel : assigne ici le PanelSettings pour qu'il soit " +
             "reapplique automatiquement au demarrage (evite qu'il se vide).")]
    public UnityEngine.UIElements.PanelSettings panelSettings;

    [Tooltip("Optionnel : le fichier GameUI.uxml")]
    public UnityEngine.UIElements.VisualTreeAsset uiDocumentAsset;

    private void StartInteractiveGame()
    {
        var map = GetComponent<MapView>();
        if (map == null) map = gameObject.AddComponent<MapView>();
        map.BuildMap(regionAssets, chronicle.citadelleId);

        // La carte occupe tout l'ecran : l'interface flotte par-dessus.
        if (Camera.main != null) Camera.main.rect = new Rect(0, 0, 1, 1);
        map.FrameToViewport();

        // Le UIDocument perd parfois ses references entre les sessions
        // de Play. On les reapplique ici si elles ont ete fournies.
        var doc = GetComponent<UnityEngine.UIElements.UIDocument>();
        if (doc == null)
        {
            Debug.LogError("Composant UIDocument absent sur cet objet.");
            return;
        }

        if (panelSettings != null && doc.panelSettings == null)
            doc.panelSettings = panelSettings;

        if (uiDocumentAsset != null && doc.visualTreeAsset == null)
            doc.visualTreeAsset = uiDocumentAsset;

        if (doc.panelSettings == null)
        {
            Debug.LogError(
                "PanelSettings manquant. Cree un asset via " +
                "Create > UI Toolkit > Panel Settings Asset, puis assigne-le " +
                "au champ 'Panel Settings' du GameBootstrap (pas seulement au UIDocument).");
            return;
        }

        var ui = GetComponent<GameUIToolkit>();
        if (ui == null)
        {
            Debug.LogError("Composant GameUIToolkit absent sur cet objet.");
            return;
        }
        ui.Init(game, turns, map);

        // TEMPORAIRE : la carte plein ecran est calee, on reintroduit l'UI
        // element par element. Pions d'Aether, marqueur de Rouille, cartes
        // heros et bandeau du bas (overlay flottant, pas d'encart dans
        // l'illustration pour ca) sont branches ; seul le libelle JOUR/NUIT
        // attend encore son tour.
        foreach (string name in new[] { "phase-label" })
        {
            var el = ui.root.Q<VisualElement>(name);
            if (el != null) el.style.display = DisplayStyle.None;
        }

        Debug.Log($"\"{chronicle.title}\" -- clique une region adjacente pour deplacer le heros selectionne.");
    }

    // Mode logs : joue quelques tours automatiquement pour verifier
    // que le pipeline fonctionne sans interface.
    private void PlayScriptedGame()
    {
        Debug.Log($"######## {chronicle.title} -- mode logs ########");
        Debug.Log($"Objectif : {turns.eventEngine.currentObjective}");

        foreach (var h in game.heroes)
            Debug.Log($"  [HEROS] {h.heroId} @ {h.currentRegionId} | cycles {h.cyclesRemaining} | volonte {h.willpower}");

        for (int day = 1; day <= 5; day++)
        {
            Debug.Log($"---------- JOUR {day} ----------");
            foreach (var h in game.heroes.ToList())
                turns.PassHero(h.heroId);

            FlushLog();

            if (turns.phase == GamePhase.Night) turns.RunNight();
            FlushLog();

            if (turns.phase == GamePhase.GameOver)
            {
                Debug.Log($"### PARTIE TERMINEE : {turns.endReason} ###");
                break;
            }
        }

        Debug.Log($"Jour {turns.day} | Rouille {game.rustLevel}/{game.rustLossThreshold}");
    }

    private void FlushLog()
    {
        foreach (string line in turns.log) Debug.Log("  " + line);
        turns.log.Clear();
    }
}
