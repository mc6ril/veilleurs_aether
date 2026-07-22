using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

// =====================================================================
// INTERFACE UI TOOLKIT
// Structure : GameUI.uxml   Style : GameUI.uss
// Ce script ne fait que brancher les donnees et les evenements.
//
// La carte occupe tout l'ecran ; les panneaux flottent par-dessus
// en verre depoli. Les moments narratifs s'affichent en cartes
// modales plutot que dans un journal.
// =====================================================================
[RequireComponent(typeof(UIDocument))]
public class GameUIToolkit : MonoBehaviour
{
    [Header("Dimensions — modifiables ici")]
    [Tooltip("Largeur de la colonne de Rouille (droite), en pixels")]
    public float rustColumnWidth = 64f;

    [Tooltip("Largeur du bandeau d'Aether (haut), en % de l'ecran")]
    [Range(20f, 90f)] public float aetherBarWidthPercent = 50f;

    [Tooltip("Largeur du bandeau du bas (objectif + actions), en % de l'ecran")]
    [Range(20f, 90f)] public float bottomBarWidthPercent = 50f;

    [Tooltip("Largeur de la fiche detaillee du Veilleur selectionne, en pixels (la hauteur suit le ratio de l'illustration)")]
    public float heroSheetWidth = 480f;

    [Tooltip("Marge exterieure des panneaux, en pixels")]
    public float panelMargin = 16f;

    // Ratio largeur/hauteur de la maquette de fiche heros (HeroData.avatar).
    // La hauteur du panneau en decoule pour ne jamais deformer l'illustration.
    private const float HeroSheetAspect = 967f / 1699f;

    private GameState state;
    private TurnController turns;
    private MapView map;

    private VisualElement root;
    private string selectedHeroId;

    // Couleurs des Veilleurs (memes que les pions sur la carte)
    public static readonly Color[] HERO_COLORS = {
        new Color(0.42f, 0.78f, 1.00f),
        new Color(0.55f, 0.88f, 0.55f),
        new Color(0.88f, 0.60f, 0.95f),
        new Color(1.00f, 0.78f, 0.42f)
    };

    // File d'attente des textes narratifs a montrer
    private Queue<string> narrativeQueue = new Queue<string>();
    private bool showingNarrative;

    // --- References aux elements ---
    private VisualElement rustTrack, aetherTrack, aetherTokens;
    private Label phaseLabel, rustValue, objectiveText, actionContext;
    private VisualElement actionButtons, objectiveBar, actionBar, overlay;

    private VisualElement heroSheetPanel;
    private Label heroSheetName, heroSheetClass, heroSheetAttack, heroSheetWillpower, heroSheetInventory;

    private VisualElement narrativeCard, participationModal, combatModal, gameoverModal;
    private Label narrativeTextLabel, participationTextLabel, combatTitle;
    private Label enemyName, enemyHpText, combatLogLabel;
    private VisualElement enemyHpFill, combatHeroesList;
    private Label gameoverTitle, gameoverText, gameoverStats;
    private Button restartBtn, quitBtn;

    private List<VisualElement> rustCells = new List<VisualElement>();

    public void Init(GameState state, TurnController turns, MapView map)
    {
        this.state = state;
        this.turns = turns;
        this.map = map;

        selectedHeroId = state.heroes.Count > 0 ? state.heroes[0].heroId : null;
        map.onRegionClicked += OnRegionClicked;

        foreach (var h in state.heroes)
        {
            var data = turns.GetHeroData(h.heroId);
            if (data != null) map.heroColors[h.heroId] = data.tokenColor;
        }

        var doc = GetComponent<UIDocument>();
        root = doc.rootVisualElement;

        CacheElements();
        ApplyDimensions();
        BuildRustTrack();
        BuildAetherTrack();
        WireButtons();

        RefreshAll();
    }

    // Applique les dimensions reglees dans l'Inspecteur.
    // Modifiables a chaud : appelle ApplyDimensions() apres changement.
    public void ApplyDimensions()
    {
        var rustCol = root.Q<VisualElement>("rust-column");
        if (rustCol != null)
        {
            rustCol.style.width = rustColumnWidth;
            rustCol.style.right = panelMargin;
            rustCol.style.top = panelMargin;
            rustCol.style.bottom = panelMargin;
        }

        var aetherBar = root.Q<VisualElement>("aether-bar");
        if (aetherBar != null)
        {
            aetherBar.style.width = Length.Percent(aetherBarWidthPercent);
            aetherBar.style.top = panelMargin;
        }

        var bottomBar = root.Q<VisualElement>("bottom-bar");
        if (bottomBar != null)
        {
            bottomBar.style.width = Length.Percent(bottomBarWidthPercent);
            bottomBar.style.bottom = panelMargin;
        }

        if (heroSheetPanel != null)
        {
            heroSheetPanel.style.width = heroSheetWidth;
            heroSheetPanel.style.height = heroSheetWidth * HeroSheetAspect;
            heroSheetPanel.style.left = panelMargin;
        }
    }

    private void CacheElements()
    {
        rustTrack     = root.Q<VisualElement>("rust-track");
        rustValue     = root.Q<Label>("rust-value");
        aetherTrack   = root.Q<VisualElement>("aether-track");
        aetherTokens  = root.Q<VisualElement>("aether-tokens");

        heroSheetPanel     = root.Q<VisualElement>("hero-sheet-panel");
        heroSheetName      = root.Q<Label>("hero-sheet-name");
        heroSheetClass     = root.Q<Label>("hero-sheet-class");
        heroSheetAttack    = root.Q<Label>("hero-sheet-attack");
        heroSheetWillpower = root.Q<Label>("hero-sheet-willpower");
        heroSheetInventory = root.Q<Label>("hero-sheet-inventory");

        phaseLabel    = root.Q<Label>("phase-label");
        objectiveBar  = root.Q<VisualElement>("objective-bar");
        objectiveText = root.Q<Label>("objective-text");
        actionBar     = root.Q<VisualElement>("action-bar");
        actionContext = root.Q<Label>("action-context");
        actionButtons = root.Q<VisualElement>("action-buttons");
        overlay       = root.Q<VisualElement>("overlay");

        narrativeCard      = root.Q<VisualElement>("narrative-card");
        narrativeTextLabel = root.Q<Label>("narrative-text");
        participationModal = root.Q<VisualElement>("participation-modal");
        participationTextLabel = root.Q<Label>("participation-text");
        combatModal      = root.Q<VisualElement>("combat-modal");
        combatTitle      = root.Q<Label>("combat-title");
        enemyName        = root.Q<Label>("enemy-name");
        enemyHpFill      = root.Q<VisualElement>("enemy-hp");
        enemyHpText      = root.Q<Label>("enemy-hp-text");
        combatHeroesList = root.Q<VisualElement>("combat-heroes");
        combatLogLabel   = root.Q<Label>("combat-log");
        gameoverModal    = root.Q<VisualElement>("gameover-modal");
        gameoverTitle    = root.Q<Label>("gameover-title");
        gameoverText     = root.Q<Label>("gameover-text");
        gameoverStats    = root.Q<Label>("gameover-stats");
        restartBtn       = root.Q<Button>("btn-restart");
        quitBtn          = root.Q<Button>("btn-quit");
    }

    private void WireButtons()
    {
        root.Q<Button>("hero-sheet-prev").clicked += () => CycleHero(-1);
        root.Q<Button>("hero-sheet-next").clicked += () => CycleHero(1);

        root.Q<Button>("narrative-continue").clicked += () =>
        {
            showingNarrative = false;
            ShowNextNarrativeOrRefresh();
        };

        root.Q<Button>("btn-join").clicked += () =>
        {
            string next = turns.pendingParticipants.FirstOrDefault();
            if (next != null) turns.SetParticipation(next, true);
            AdvanceIfSpent();
            RefreshAll();
        };

        root.Q<Button>("btn-decline").clicked += () =>
        {
            string next = turns.pendingParticipants.FirstOrDefault();
            if (next != null) turns.SetParticipation(next, false);
            AdvanceIfSpent();
            RefreshAll();
        };

        // Fin de partie : on recharge la scene entiere pour repartir d'un
        // etat totalement propre (aucun etat de partie ne survit).
        restartBtn.clicked += () =>
        {
            MainMenuController.openSetupOnLoad = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        };

        quitBtn.clicked += () =>
        {
            MainMenuController.openSetupOnLoad = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        };
    }

    // ═══════════════ CONSTRUCTION DES PISTES ═══════════════

    private void BuildRustTrack()
    {
        rustTrack.Clear();
        rustCells.Clear();

        for (int i = 1; i <= state.rustLossThreshold; i++)
        {
            var cell = new VisualElement();
            cell.AddToClassList("rust-cell");

            var lbl = new Label(i.ToString());
            lbl.AddToClassList("rust-cell-label");
            cell.Add(lbl);

            rustTrack.Add(cell);
            rustCells.Add(cell);
        }
    }

    private void BuildAetherTrack()
    {
        aetherTrack.Clear();

        int maxC = turns.cyclesPerDay;

        for (int i = 0; i < maxC; i++)
        {
            var c = new VisualElement();
            c.AddToClassList("aether-cell");

            var lbl = new Label((maxC - i).ToString());
            lbl.AddToClassList("aether-cell-label");
            c.Add(lbl);

            aetherTrack.Add(c);
        }
    }

    // ═══════════════ RAFRAICHISSEMENT ═══════════════

    private void RefreshAll()
    {
        map.selectedHeroId = selectedHeroId;
        map.RefreshTokens(state, turns.creatures);
        HighlightReachable();

        DrainTurnLog();

        RefreshRust();
        RefreshAether();
        RefreshPhase();
        RefreshHeroSheet();
        RefreshObjective();
        RefreshActions();
        RefreshModals();
    }

    // Les messages du moteur partent en Console ; les textes narratifs
    // sont extraits pour etre presentes en cartes.
    private void DrainTurnLog()
    {
        foreach (string line in turns.log)
            Debug.Log($"[Veilleurs] {line}");
        turns.log.Clear();

        var engine = turns.eventEngine;
        if (engine != null && engine.pendingNarratives.Count > 0)
        {
            foreach (string n in engine.pendingNarratives)
                narrativeQueue.Enqueue(n);
            engine.pendingNarratives.Clear();
        }
    }

    private void RefreshRust()
    {
        int cur = Mathf.Clamp(state.rustLevel, 0, state.rustLossThreshold);
        int max = state.rustLossThreshold;

        for (int i = 0; i < rustCells.Count; i++)
        {
            int level = i + 1;
            var cell = rustCells[i];

            cell.RemoveFromClassList("rust-cell-filled");
            cell.RemoveFromClassList("rust-cell-critical");
            cell.RemoveFromClassList("rust-cell-final");
            cell.RemoveFromClassList("rust-cell-final-filled");
            cell.RemoveFromClassList("rust-cell-event");

            bool filled = level <= cur;
            bool isFinal = level == max;

            if (isFinal)
                cell.AddToClassList(filled ? "rust-cell-final-filled" : "rust-cell-final");
            else if (filled)
                cell.AddToClassList(level > max * 0.66f ? "rust-cell-critical" : "rust-cell-filled");

            if (turns.eventEngine != null && turns.eventEngine.HasRustEventAt(level))
                cell.AddToClassList("rust-cell-event");
        }

        rustValue.text = $"{cur}/{max}";
    }

    private void RefreshAether()
    {
        aetherTokens.Clear();

        int total = turns.cyclesPerDay;
        var slotOccupancy = new Dictionary<int, int>();

        // Le heros selectionne est traite en dernier : quand plusieurs pions
        // se superposent au meme cran (cycles identiques), le sien reste
        // au-dessus et son halo de selection reste visible.
        var ordered = state.heroes
            .Select((h, i) => (hero: h, index: i))
            .OrderBy(t => t.hero.heroId == selectedHeroId ? 1 : 0);

        foreach (var (h, i) in ordered)
        {
            int remaining = h.cyclesRemaining;
            int slot = Mathf.Clamp(total - remaining, 0, total - 1);

            slotOccupancy.TryGetValue(slot, out int stackIndex);
            slotOccupancy[slot] = stackIndex + 1;

            var token = new VisualElement();
            token.AddToClassList("aether-token");
            token.style.backgroundColor = h.IsDown ? Color.gray : HeroColorFor(i, h.heroId);

            // Position en pourcentage de la piste ; un leger decalage vertical
            // separe les pions qui partagent le meme cran.
            float pct = (slot + 0.5f) / total * 100f;
            token.style.left = Length.Percent(pct);
            token.style.top = stackIndex * 4f;

            if (h.heroId == selectedHeroId)
                token.AddToClassList("aether-token-selected");

            aetherTokens.Add(token);
        }
    }

    private void RefreshPhase()
    {
        phaseLabel.text = turns.phase == GamePhase.Night ? "NUIT" : "JOUR";
    }

    // Fiche detaillee du Veilleur actuellement selectionne. Les fleches
    // de la fiche (hero-sheet-prev/next) permettent de changer de heros.
    private void RefreshHeroSheet()
    {
        HeroState h = selectedHeroId != null ? state.GetHero(selectedHeroId) : null;
        HeroData data = selectedHeroId != null ? turns.GetHeroData(selectedHeroId) : null;

        bool show = h != null && data != null;
        Show(heroSheetPanel, show);
        if (!show) return;

        heroSheetName.text = data.displayName;
        heroSheetClass.text = data.className;
        heroSheetAttack.text = $"{data.attackPower}";
        heroSheetWillpower.text = $"{Mathf.Max(0, h.willpower)} / {data.startingWillpower}";

        Show(heroSheetInventory, h.inventory.Count > 0);
        if (h.inventory.Count > 0) heroSheetInventory.text = $"◈{h.inventory.Count}";

        heroSheetPanel.style.backgroundImage = data.avatar != null
            ? new StyleBackground(data.avatar)
            : new StyleBackground(StyleKeyword.None);
    }

    // Passe au Veilleur suivant/precedent (ignore ceux tombes). Remplace
    // l'ancienne liste cliquable de heroes-panel : on cycle depuis la fiche.
    private void CycleHero(int direction)
    {
        if (state.heroes.Count == 0) return;

        int idx = state.heroes.FindIndex(hh => hh.heroId == selectedHeroId);
        if (idx < 0) idx = 0;

        for (int step = 0; step < state.heroes.Count; step++)
        {
            idx = (idx + direction + state.heroes.Count) % state.heroes.Count;
            if (!state.heroes[idx].IsDown)
            {
                selectedHeroId = state.heroes[idx].heroId;
                RefreshAll();
                return;
            }
        }
    }

    // Si le heros selectionne vient d'epuiser tous ses Cycles (deplacement,
    // combat...), inutile d'attendre un clic sur "Passer le tour" : on
    // avance directement sur le prochain qui peut encore agir.
    private void AdvanceIfSpent()
    {
        HeroState h = selectedHeroId != null ? state.GetHero(selectedHeroId) : null;
        if (h != null && !turns.CanHeroAct(h))
            SelectNextActingHero();
    }

    // Passe au prochain Veilleur qui peut encore agir aujourd'hui (vivant,
    // n'a pas passe, a de quoi depenser). Si personne ne peut plus agir,
    // la selection ne change pas (la nuit va tomber via CheckNightFalls).
    private void SelectNextActingHero()
    {
        if (state.heroes.Count == 0) return;

        int idx = state.heroes.FindIndex(h => h.heroId == selectedHeroId);
        if (idx < 0) idx = 0;

        for (int step = 1; step <= state.heroes.Count; step++)
        {
            HeroState candidate = state.heroes[(idx + step) % state.heroes.Count];
            if (turns.CanHeroAct(candidate))
            {
                selectedHeroId = candidate.heroId;
                return;
            }
        }
    }

    private void RefreshObjective()
    {
        string obj = turns.eventEngine != null ? turns.eventEngine.currentObjective : "";
        objectiveText.text = obj;
        Show(objectiveBar, !string.IsNullOrEmpty(obj));
    }

    private void RefreshActions()
    {
        actionButtons.Clear();

        HeroState h = selectedHeroId != null ? state.GetHero(selectedHeroId) : null;
        bool anyAction = false;

        if (turns.phase == GamePhase.Day && h != null)
        {
            actionContext.text = h.currentRegionId.ToUpper().Replace("_", " ");

            foreach (var c in turns.CreaturesAt(h.currentRegionId))
            {
                var btn = new Button(() => { turns.AttackCreature(c.instanceId); RefreshAll(); })
                { text = $"Affronter {c.displayName}" };
                btn.AddToClassList("btn");
                btn.AddToClassList("btn-danger");
                actionButtons.Add(btn);
                anyAction = true;
            }

            foreach (string item in turns.ItemsAt(h.currentRegionId))
            {
                var btn = new Button(() => { turns.PickUpItem(selectedHeroId, item); RefreshAll(); })
                { text = $"Ramasser {item}" };
                btn.AddToClassList("btn");
                btn.AddToClassList("btn-primary");
                actionButtons.Add(btn);
                anyAction = true;
            }

            var pass = new Button(() =>
            {
                turns.PassHero(selectedHeroId);
                AdvanceIfSpent();
                RefreshAll();
            })
            { text = "Passer le tour" };
            pass.AddToClassList("btn");
            actionButtons.Add(pass);
            anyAction = true;
        }
        else if (turns.phase == GamePhase.Night)
        {
            actionContext.text = "LA NUIT TOMBE SUR THÉRA";

            var btn = new Button(() => { turns.RunNight(); RefreshAll(); })
            { text = "Résoudre la nuit" };
            btn.AddToClassList("btn");
            btn.AddToClassList("btn-warning");
            actionButtons.Add(btn);
            anyAction = true;
        }

        Show(actionBar, anyAction);
    }

    // ═══════════════ MODALES ═══════════════

    private void RefreshModals()
    {
        // Priorite : narratif > participation > combat > fin
        if (narrativeQueue.Count > 0 && !showingNarrative)
        {
            ShowNextNarrativeOrRefresh();
            return;
        }

        if (showingNarrative) return;

        bool participation = turns.phase == GamePhase.AwaitingCombatParticipants;
        bool combat = turns.phase == GamePhase.Combat && turns.activeCombat != null;
        bool over = turns.phase == GamePhase.GameOver;

        Show(participationModal, participation);
        Show(combatModal, combat);
        Show(gameoverModal, over);
        Show(narrativeCard, false);
        Show(overlay, participation || combat || over);

        if (participation) FillParticipation();
        if (combat) FillCombat();
        if (over) FillGameOver();
    }

    private void ShowNextNarrativeOrRefresh()
    {
        if (narrativeQueue.Count > 0)
        {
            showingNarrative = true;
            narrativeTextLabel.text = narrativeQueue.Dequeue();

            Show(overlay, true);
            Show(narrativeCard, true);
            Show(participationModal, false);
            Show(combatModal, false);
            Show(gameoverModal, false);
        }
        else
        {
            showingNarrative = false;
            RefreshModals();
        }
    }

    private void FillParticipation()
    {
        string next = turns.pendingParticipants.FirstOrDefault();
        string enemy = turns.combatTarget != null ? turns.combatTarget.displayName : "?";
        participationTextLabel.text = next != null
            ? $"{enemy} se dresse devant vous.\n\n{next} rejoint-il le combat ?"
            : "";
    }

    private void FillCombat()
    {
        var c = turns.activeCombat;
        if (c == null) return;

        combatTitle.text = "AFFRONTEMENT";
        enemyName.text = c.enemy.name;

        float pct = c.enemy.maxWillpower > 0
            ? Mathf.Clamp01((float)c.enemy.willpower / c.enemy.maxWillpower) * 100f
            : 0f;
        enemyHpFill.style.width = Length.Percent(pct);
        enemyHpText.text = $"{Mathf.Max(0, c.enemy.willpower)} / {c.enemy.maxWillpower}";

        combatHeroesList.Clear();
        foreach (var ch in c.heroes)
        {
            var row = new VisualElement();
            row.AddToClassList("combat-hero-row");
            if (ch.retired || ch.IsDown) row.AddToClassList("combat-hero-retired");

            var n = new Label(ch.name);
            n.AddToClassList("combat-hero-name");
            row.Add(n);

            string st = ch.IsDown ? "à terre" : ch.retired ? "retiré" : $"♥{ch.willpower} · {ch.cyclesRemaining}◈";
            var s = new Label(st);
            s.AddToClassList("combat-hero-state");
            row.Add(s);

            combatHeroesList.Add(row);
        }

        // Dernier evenement du combat
        combatLogLabel.text = c.log.Count > 0 ? c.log[c.log.Count - 1] : "";
    }

    private void FillGameOver()
    {
        bool win = turns.endReason == GameEndReason.Victory;

        gameoverTitle.text = win ? "CHRONIQUE ACCOMPLIE" : "LA ROUILLE L'EMPORTE";
        gameoverTitle.EnableInClassList("gameover-title-defeat", !win);

        gameoverText.text = win
            ? "La Relique rejoint le Cœur. Théra respire encore — pour cette fois."
            : turns.endReason == GameEndReason.RustMax
                ? "La corruption a submergé le Cœur-Citadelle."
                : "Les derniers Veilleurs sont tombés.";

        gameoverStats.text = $"JOUR {turns.day}  ·  ROUILLE {state.rustLevel}/{state.rustLossThreshold}";
    }

    // ═══════════════ INTERACTION CARTE ═══════════════

    private void OnRegionClicked(string regionId)
    {
        if (turns.phase != GamePhase.Day || selectedHeroId == null) return;
        if (showingNarrative) return;

        HeroState h = state.GetHero(selectedHeroId);
        if (h == null || h.currentRegionId == regionId) return;

        ActionResult r = turns.MoveHeroTowards(selectedHeroId, regionId);
        if (!r.success) Debug.Log($"[Veilleurs] {r.message}");

        AdvanceIfSpent();
        RefreshAll();
    }

    private void HighlightReachable()
    {
        HeroState h = selectedHeroId != null ? state.GetHero(selectedHeroId) : null;
        if (h == null) { map.HighlightReachable(null); return; }

        int budget = h.cyclesRemaining;
        map.HighlightReachable(state.ReachableWithinBudget(h.currentRegionId, budget));
    }

    // ═══════════════ UTILITAIRES ═══════════════

    private void Show(VisualElement e, bool visible)
    {
        if (e == null) return;
        e.EnableInClassList("hidden", !visible);
    }

    public static Color HeroColor(int i) => HERO_COLORS[i % HERO_COLORS.Length];

    // Couleur d'identite d'un heros : celle de sa fiche HeroData (pion sur
    // la carte compris) si disponible, sinon repli sur la palette fixe.
    private Color HeroColorFor(int index, string heroId)
    {
        var data = turns.GetHeroData(heroId);
        return data != null ? data.tokenColor : HeroColor(index);
    }
}
