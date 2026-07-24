using UnityEngine;
using UnityEngine.UIElements;

// =====================================================================
// INTERFACE UI TOOLKIT
// Structure : GameUI.uxml   Style : GameUI.uss
// Ce script ne fait que brancher les donnees et les evenements.
//
// La carte (Assets/Art/Carte.png) dessine deja le cadre Æther/Rouille/
// Heros : il n'y a plus de panneaux decoratifs par-dessus, seulement des
// elements dynamiques (pions, marqueur, cartes) positionnes en % de
// l'illustration (pas de l'ecran entier : la camera ne la cadre pas
// forcement plein cadre, cf. mapScreenRect). Les moments narratifs
// s'affichent en cartes modales plutot que dans un journal.
//
// Facade fine (meme patron que MapView) : les champs Inspecteur et
// l'etat partage (root, state/turns/map, hero selectionne, overlay)
// restent ici ; le travail est delegue aux sous-classes :
//  - RustTrackPanel   : marqueur de Rouille sur la piste 1-12 (droite)
//  - AetherTrackPanel : pions de Cycles sur les 6 cercles (haut)
//  - HeroSheetPanel   : cartes des Veilleurs participants (4 cases, gauche)
//  - ActionBarPanel   : objectif + actions disponibles (bandeau du bas)
//  - NarrativePanel   : file des cartes narratives scenarisees
//  - CombatModals     : participation / combat / fin de partie
// =====================================================================
[RequireComponent(typeof(UIDocument))]
public class GameUIToolkit : MonoBehaviour
{
    [Header("Dimensions — modifiables ici")]
    [Tooltip("Largeur du bandeau du bas (objectif + actions), en % de l'ecran")]
    [Range(20f, 90f)] public float bottomBarWidthPercent = 50f;

    [Tooltip("Marge exterieure du bandeau du bas, en pixels")]
    public float panelMargin = 16f;

    [Header("Calage sur l'illustration (Assets/Art/Carte.png) — en % de l'illustration")]
    [Tooltip("x du centre du 1er cercle d'Aether (celui de gauche)")]
    public float aetherRowX1Percent = 38.25f;
    [Tooltip("x du centre du 6e cercle d'Aether (celui de droite)")]
    public float aetherRowX6Percent = 59.3f;
    [Tooltip("y des cercles d'Aether")]
    public float aetherRowYPercent = 5.9f;

    [Tooltip("x de la colonne de Rouille")]
    public float rustTrackXPercent = 93.9f;
    [Tooltip("y du cercle '1' (bas de la piste)")]
    public float rustTrackBottomYPercent = 81.9f;
    [Tooltip("y du cercle le plus haut de la piste (niveau = rustLossThreshold)")]
    public float rustTrackTopYPercent = 23.5f;

    [Header("Icones")]
    [Tooltip("Icone du marqueur de Rouille sur la piste (Assets/Art/Marker)")]
    public Sprite rustMarkerIcon;

    [Tooltip("x du bord gauche des cases Heros")]
    public float heroCardXPercent = 2.3f;
    [Tooltip("largeur d'une case Heros")]
    public float heroCardWidthPercent = 14.4f;
    [Tooltip("hauteur d'une case Heros")]
    public float heroCardHeightPercent = 16.3f;
    [Tooltip("y du haut de chacune des 4 cases Heros, de haut en bas")]
    public float[] heroCardTopPercents = { 10.3f, 30.3f, 50.6f, 71.0f };

    internal GameState state;
    internal TurnController turns;
    internal MapView map;

    internal VisualElement root;
    internal string selectedHeroId;

    // Rectangle ecran (espace du panel UI Toolkit, en pixels) occupe par
    // l'illustration de la carte. La camera ne couvre PAS forcement tout
    // l'ecran (marge de cadrage, ratio d'ecran different de celui de
    // l'image) : les reperes en % (aetherRowX1Percent etc.) sont donc
    // exprimes en % de CE rectangle, pas de l'ecran entier, et convertis
    // via MapPercentXToPanel/YToPanel/WidthToPanel/HeightToPanel.
    internal Rect mapScreenRect;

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
        phaseLabel.pickingMode = PickingMode.Ignore;

        rustPanel   = new RustTrackPanel(this);
        aetherPanel = new AetherTrackPanel(this);
        heroSheet   = new HeroSheetPanel(this);
        actionBar   = new ActionBarPanel(this);
        narrative   = new NarrativePanel(this);
        modals      = new CombatModals(this);
        intro       = new IntroPanel(this);

        // Recalcule le rectangle ecran de la carte a chaque redimensionnement
        // du panel (fenetre de jeu redimensionnee, changement de resolution) :
        // les reperes en % sur l'illustration doivent rester alignes.
        root.RegisterCallback<GeometryChangedEvent>(_ =>
        {
            RecomputeMapScreenRect();
            ApplyDimensions();
        });

        RecomputeMapScreenRect();
        ApplyDimensions();
        heroSheet.Build();

        RefreshAll();
        intro.ShowIfNeeded();
    }

    // Recalcule mapScreenRect : la boite ecran (espace panel UI Toolkit)
    // occupee par l'illustration de fond, deduite des bornes monde de
    // MapBackgroundRenderer projetees par la camera. La camera peut ne pas
    // couvrir tout l'ecran (cameraMargin, ratio d'ecran != ratio image) :
    // sans ce recalage, les elements poses en % de l'ecran entier
    // partiraient dans le vide des que la carte n'est pas plein cadre.
    private void RecomputeMapScreenRect()
    {
        if (map == null || map.backgroundImage == null || Camera.main == null || root?.panel == null) return;

        float halfW = map.backgroundWidth * 0.5f;
        float spriteAspect = map.backgroundImage.bounds.size.y / map.backgroundImage.bounds.size.x;
        float halfH = halfW * spriteAspect;

        Vector2 p1 = WorldToPanel(new Vector3(-halfW, halfH, 0f));
        Vector2 p2 = WorldToPanel(new Vector3(halfW, -halfH, 0f));

        float x = Mathf.Min(p1.x, p2.x);
        float y = Mathf.Min(p1.y, p2.y);
        mapScreenRect = new Rect(x, y, Mathf.Abs(p2.x - p1.x), Mathf.Abs(p2.y - p1.y));
    }

    private Vector2 WorldToPanel(Vector3 worldPos)
    {
        Vector2 screenPos = Camera.main.WorldToScreenPoint(worldPos);
        return RuntimePanelUtils.ScreenToPanel(root.panel, screenPos);
    }

    internal float MapPercentXToPanel(float xPercent) => mapScreenRect.x + xPercent / 100f * mapScreenRect.width;
    internal float MapPercentYToPanel(float yPercent) => mapScreenRect.y + yPercent / 100f * mapScreenRect.height;
    internal float MapPercentWidthToPanel(float percent) => percent / 100f * mapScreenRect.width;
    internal float MapPercentHeightToPanel(float percent) => percent / 100f * mapScreenRect.height;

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

    // Tant qu'un panneau bloquant (le bandeau du bas) est visible, TOUS les
    // clics carte sont ignores, quelle que soit la position du pointeur :
    // plus simple et fiable que de detecter precisement le survol (essaye
    // et rate deux fois). Il faut cacher le panneau (bouton toggle) pour
    // pouvoir cliquer la carte.
    internal static bool IsPointerOverUI() => blockingPanelVisible;
    private static bool blockingPanelVisible;

    internal static void SetBlockingPanelVisible(bool visible) => blockingPanelVisible = visible;
}
