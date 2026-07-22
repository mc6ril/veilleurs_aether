using UnityEngine;
using UnityEngine.UIElements;

// =====================================================================
// INTERFACE UI TOOLKIT
// Structure : GameUI.uxml   Style : GameUI.uss
// Ce script ne fait que brancher les donnees et les evenements.
//
// La carte occupe tout l'ecran ; les panneaux flottent par-dessus
// en verre depoli. Les moments narratifs s'affichent en cartes
// modales plutot que dans un journal.
//
// Facade fine (meme patron que MapView) : les champs Inspecteur et
// l'etat partage (root, state/turns/map, hero selectionne, overlay)
// restent ici ; le travail est delegue aux sous-classes :
//  - RustTrackPanel   : piste de Rouille (colonne de droite)
//  - AetherTrackPanel : piste de Cycles (bandeau du haut) + pions
//  - HeroSheetPanel   : fiche du Veilleur selectionne + navigation
//  - ActionBarPanel   : objectif + actions disponibles (bandeau du bas)
//  - NarrativePanel   : file des cartes narratives scenarisees
//  - CombatModals     : participation / combat / fin de partie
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

    internal GameState state;
    internal TurnController turns;
    internal MapView map;

    internal VisualElement root;
    internal string selectedHeroId;

    // Element partage par NarrativePanel et CombatModals (une seule
    // modale a la fois derriere un fond assombri).
    internal VisualElement overlay;
    private Label phaseLabel;

    // Couleurs des Veilleurs (memes que les pions sur la carte)
    public static readonly Color[] HERO_COLORS = {
        new Color(0.42f, 0.78f, 1.00f),
        new Color(0.55f, 0.88f, 0.55f),
        new Color(0.88f, 0.60f, 0.95f),
        new Color(1.00f, 0.78f, 0.42f)
    };

    internal RustTrackPanel rustPanel;
    internal AetherTrackPanel aetherPanel;
    internal HeroSheetPanel heroSheet;
    internal ActionBarPanel actionBar;
    internal NarrativePanel narrative;
    internal CombatModals modals;
    internal IntroPanel intro;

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

        overlay    = root.Q<VisualElement>("overlay");
        phaseLabel = root.Q<Label>("phase-label");

        rustPanel   = new RustTrackPanel(this);
        aetherPanel = new AetherTrackPanel(this);
        heroSheet   = new HeroSheetPanel(this);
        actionBar   = new ActionBarPanel(this);
        narrative   = new NarrativePanel(this);
        modals      = new CombatModals(this);
        intro       = new IntroPanel(this);

        ApplyDimensions();
        rustPanel.Build();
        aetherPanel.Build();

        RefreshAll();
        intro.ShowIfNeeded();
    }

    // Applique les dimensions reglees dans l'Inspecteur.
    // Modifiables a chaud : appelle ApplyDimensions() apres changement.
    public void ApplyDimensions()
    {
        rustPanel?.ApplyDimensions();
        aetherPanel?.ApplyDimensions();
        actionBar?.ApplyDimensions();
        heroSheet?.ApplyDimensions();
    }

    internal void RefreshAll()
    {
        map.selectedHeroId = selectedHeroId;
        map.RefreshTokens(state, turns.creatures);
        HighlightReachable();

        narrative.DrainTurnLog();

        rustPanel.Refresh();
        aetherPanel.Refresh();
        RefreshPhase();
        heroSheet.Refresh();
        actionBar.RefreshObjective();
        actionBar.RefreshActions();
        modals.RefreshModals();
    }

    private void RefreshPhase()
    {
        phaseLabel.text = turns.phase == GamePhase.Night ? "NUIT" : "JOUR";
    }

    // ═══════════════ INTERACTION CARTE ═══════════════

    private void OnRegionClicked(string regionId)
    {
        if (turns.phase != GamePhase.Day || selectedHeroId == null) return;
        if (narrative.IsShowing) return;
        if (intro.IsShowing) return;

        HeroState h = state.GetHero(selectedHeroId);
        if (h == null || h.currentRegionId == regionId) return;

        ActionResult r = turns.MoveHeroTowards(selectedHeroId, regionId);
        if (!r.success) Debug.Log($"[Veilleurs] {r.message}");

        heroSheet.AdvanceIfSpent();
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

    internal void Show(VisualElement e, bool visible)
    {
        if (e == null) return;
        e.EnableInClassList("hidden", !visible);
    }

    public static Color HeroColor(int i) => HERO_COLORS[i % HERO_COLORS.Length];

    // Couleur d'identite d'un heros : celle de sa fiche HeroData (pion sur
    // la carte compris) si disponible, sinon repli sur la palette fixe.
    internal Color HeroColorFor(int index, string heroId)
    {
        var data = turns.GetHeroData(heroId);
        return data != null ? data.tokenColor : HeroColor(index);
    }
}
