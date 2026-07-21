using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// Ecran-titre : "Nouvelle partie" ouvre un panneau de configuration
// (choix des heros, scenario, difficulte) puis active le GameBootstrap
// avec les reglages choisis. Ce script ne connait rien du deroulement
// de la partie -- il ne fait que parametrer et declencher GameBootstrap.
[RequireComponent(typeof(UIDocument))]
public class MainMenuController : MonoBehaviour
{
    [Header("Cible a lancer")]
    [Tooltip("Le GameBootstrap a activer une fois la partie configuree. " +
             "Doit rester desactive dans la scene tant que le menu est affiche.")]
    public GameBootstrap bootstrap;

    [Header("Chroniques disponibles")]
    public string chroniclesPath = "Chronicles";

    [Header("Catalogue de heros")]
    public string heroesPath = "Heroes";

    private VisualElement root, homeScreen, setupScreen, heroSelectList;
    private Label scenarioSubtitleLabel, heroSelectHintLabel;
    private DropdownField scenarioDropdown, difficultyDropdown;
    private Button newGameBtn, backBtn, launchBtn;

    private ChronicleData[] chronicles = System.Array.Empty<ChronicleData>();
    private ChronicleData selectedChronicle;

    private Dictionary<string, HeroData> heroCatalog = new Dictionary<string, HeroData>();
    private HashSet<string> selectedHeroIds = new HashSet<string>();

    // Statique : survit au rechargement de scene (Rejouer/Quitter depuis
    // l'ecran de fin) pour savoir sur quel ecran atterrir au redemarrage.
    public static bool openSetupOnLoad;

    void Awake()
    {
        root = GetComponent<UIDocument>().rootVisualElement;

        CacheElements();
        LoadHeroCatalog();
        LoadChronicles();
        WireButtons();

        if (openSetupOnLoad)
        {
            openSetupOnLoad = false;
            ShowSetup();
        }
        else
        {
            ShowHome();
        }
    }

    private void CacheElements()
    {
        homeScreen  = root.Q<VisualElement>("home-screen");
        setupScreen = root.Q<VisualElement>("setup-screen");

        scenarioSubtitleLabel = root.Q<Label>("scenario-subtitle");
        heroSelectList        = root.Q<VisualElement>("hero-select-list");
        heroSelectHintLabel   = root.Q<Label>("hero-select-hint");

        scenarioDropdown   = root.Q<DropdownField>("scenario-dropdown");
        difficultyDropdown = root.Q<DropdownField>("difficulty-dropdown");

        newGameBtn  = root.Q<Button>("btn-new-game");
        backBtn     = root.Q<Button>("btn-back");
        launchBtn   = root.Q<Button>("btn-launch");
    }

    private void LoadHeroCatalog()
    {
        heroCatalog = Resources.LoadAll<HeroData>(heroesPath)
            .Where(h => h != null && !string.IsNullOrEmpty(h.id))
            .ToDictionary(h => h.id, h => h);

        if (heroCatalog.Count == 0)
            Debug.LogError($"Aucun heros dans Resources/{heroesPath}. Impossible de proposer un choix.");
    }

    private void LoadChronicles()
    {
        chronicles = Resources.LoadAll<ChronicleData>(chroniclesPath)
            .Where(c => c != null && !string.IsNullOrEmpty(c.id))
            .OrderBy(c => c.title)
            .ToArray();

        if (chronicles.Length == 0)
        {
            Debug.LogError($"Aucune chronique dans Resources/{chroniclesPath}. Impossible de lancer une partie.");
            newGameBtn.SetEnabled(false);
            return;
        }

        scenarioDropdown.choices = chronicles.Select(c => c.title).ToList();
        scenarioDropdown.index = 0;
        SelectChronicle(0);

        // Difficulte : un seul palier pour l'instant, reserve pour plus tard.
        difficultyDropdown.choices = new List<string> { "Normal" };
        difficultyDropdown.index = 0;
        difficultyDropdown.SetEnabled(false);
        difficultyDropdown.tooltip = "Bientot disponible.";
    }

    private void WireButtons()
    {
        newGameBtn.clicked += ShowSetup;
        backBtn.clicked += ShowHome;
        launchBtn.clicked += LaunchGame;

        scenarioDropdown.RegisterValueChangedCallback(_ => SelectChronicle(scenarioDropdown.index));
    }

    private void SelectChronicle(int index)
    {
        if (chronicles.Length == 0) return;

        index = Mathf.Clamp(index, 0, chronicles.Length - 1);
        selectedChronicle = chronicles[index];
        scenarioSubtitleLabel.text = selectedChronicle.subtitle;

        // Par defaut, tous les heros de la chronique sont proposes coches.
        selectedHeroIds = new HashSet<string>(selectedChronicle.heroIds);

        BuildHeroChips();
    }

    // Une case a cocher par heros de la chronique : cliquer l'ajoute ou le
    // retire de la partie. Le nombre de joueurs decoule simplement du
    // nombre de heros coches.
    private void BuildHeroChips()
    {
        heroSelectList.Clear();
        if (selectedChronicle == null) return;

        foreach (string heroId in selectedChronicle.heroIds)
        {
            heroCatalog.TryGetValue(heroId, out HeroData data);
            string displayName = data != null ? data.displayName : heroId;
            string className = data != null ? data.className : "";
            Color dotColor = data != null ? data.tokenColor : new Color(0.55f, 0.6f, 0.7f);

            var chip = new VisualElement();
            chip.AddToClassList("hero-chip");
            chip.EnableInClassList("hero-chip-selected", selectedHeroIds.Contains(heroId));

            var dot = new VisualElement();
            dot.AddToClassList("hero-chip-dot");
            dot.style.backgroundColor = dotColor;
            chip.Add(dot);

            var name = new Label(displayName);
            name.AddToClassList("hero-chip-name");
            chip.Add(name);

            if (!string.IsNullOrEmpty(className))
            {
                var cls = new Label(className);
                cls.AddToClassList("hero-chip-class");
                chip.Add(cls);
            }

            var check = new Label("✓");
            check.AddToClassList("hero-chip-check");
            chip.Add(check);

            chip.RegisterCallback<ClickEvent>(_ => ToggleHero(heroId, chip));
            heroSelectList.Add(chip);
        }

        RefreshHeroSelectionState();
    }

    private void ToggleHero(string heroId, VisualElement chip)
    {
        if (selectedHeroIds.Contains(heroId))
            selectedHeroIds.Remove(heroId);
        else
            selectedHeroIds.Add(heroId);

        chip.EnableInClassList("hero-chip-selected", selectedHeroIds.Contains(heroId));
        RefreshHeroSelectionState();
    }

    private void RefreshHeroSelectionState()
    {
        int count = selectedHeroIds.Count;
        heroSelectHintLabel.text = count == 0
            ? "Choisis au moins un heros."
            : $"{count} heros selectionne(s).";
        launchBtn.SetEnabled(count > 0);
    }

    private void LaunchGame()
    {
        if (selectedChronicle == null || bootstrap == null || selectedHeroIds.Count == 0) return;

        bootstrap.chronicleId = selectedChronicle.id;
        bootstrap.selectedHeroIds = new List<string>(selectedHeroIds);

        bootstrap.gameObject.SetActive(true);
        gameObject.SetActive(false);
    }

    private void ShowHome()
    {
        Show(homeScreen, true);
        Show(setupScreen, false);
    }

    private void ShowSetup()
    {
        Show(homeScreen, false);
        Show(setupScreen, true);
    }

    private void Show(VisualElement e, bool visible) => e.EnableInClassList("hidden", !visible);
}
