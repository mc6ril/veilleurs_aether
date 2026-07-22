using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// =====================================================================
// AFFICHAGE PLACEHOLDER DE LA CARTE
// Genere tout par code : pas d'assets graphiques necessaires.
//  - chaque region = un cercle (sprite genere)
//  - positions calculees en anneaux concentriques depuis la Citadelle
//  - les liaisons entre regions ne sont dessinees que dans l'editeur de
//    carte (Assets/Editor/MapEditorWindow.cs) ; en jeu, l'illustration
//    de fond (Assets/Art/Carte.png) montre deja les routes.
//
// Facade fine : la config (champs [Header]) et l'etat partage
// (regionPositions, mapRoot, circleSprite) restent ici pour rester
// compatibles avec les valeurs deja reglees dans les scenes/prefabs.
// Le travail est delegue aux sous-classes :
//  - MapLayoutSolver      : calcul des positions
//  - MapBackgroundRenderer: illustration de fond
//  - MapGraphRenderer     : pastilles de region + etiquettes
//  - MapTokenRenderer     : pions (heros / creatures)
//  - MapCameraController  : cadrage camera
//  - MapInteraction       : clic sur une region + surbrillance
// =====================================================================
public class MapView : MonoBehaviour
{
    [Header("Disposition")]
    [Tooltip("Distance entre deux anneaux")]
    public float ringSpacing = 2.2f;
    [Tooltip("Taille des pastilles de region")]
    public float nodeSize = 0.8f;
    [Tooltip("Taille des pastilles de chemin (plus petites)")]
    public float pathNodeSize = 0.3f;
    [Tooltip("Rayon cliquable minimum (unites monde), independant de la taille " +
             "visuelle des pastilles : reste facile a cliquer meme quand elles " +
             "sont petites/discretes sur l'illustration")]
    public float clickRadius = 0.5f;

    [Header("Rendu avec illustration")]
    [Tooltip("Quand une illustration est utilisee : pastilles translucides, " +
             "pour ne pas masquer le dessin")]
    public bool subtleOverlay = true;
    [Range(0f, 1f)] public float nodeOpacityOnImage = 0.55f;

    [Tooltip("Masquer les noms de lieux (l'illustration les affiche deja)")]
    public bool hideLabelsOnImage = true;

    [Header("Illustration de fond")]
    [Tooltip("La carte illustree (glisse le sprite ici, ou laisse vide pour un fond uni)")]
    public Sprite backgroundImage;
    [Tooltip("Largeur de l'illustration en unites monde")]
    public float backgroundWidth = 30f;
    [Tooltip("Opacite de l'illustration")]
    [Range(0f, 1f)] public float backgroundOpacity = 1f;

    [Header("Camera")]
    [Tooltip("Marge autour du graphe (1.0 = ajuste au plus juste). " +
             "Avec une illustration de fond, le cadrage couvre toute son " +
             "etendue : une grande marge agrandit surtout les bords vides.")]
    public float cameraMargin = 1.05f;
    [Tooltip("Etirement horizontal du graphe pour remplir une zone large")]
    public float horizontalStretch = 1.15f;
    public Color backgroundColor = new Color(0.05f, 0.06f, 0.09f);

    [Header("Placement par forces")]
    public int layoutIterations = 600;
    public float repulsion = 3.0f;
    public float springStrength = 0.06f;
    public float idealLinkLength = 2.0f;
    public float radialStrength = 0.35f;
    public float damping = 0.85f;

    [Header("Couleurs")]
    public Color colorCitadelle = new Color(0.95f, 0.8f, 0.3f);
    public Color colorStart = new Color(0.4f, 0.8f, 0.5f);
    public Color colorPath = new Color(0.45f, 0.45f, 0.5f);
    public Color colorRuins = new Color(0.6f, 0.55f, 0.75f);
    public Color colorCorrupted = new Color(0.85f, 0.4f, 0.25f);
    public Color colorDefault = new Color(0.55f, 0.6f, 0.7f);

    [Header("Pions")]
    public Color colorHero = new Color(0.35f, 0.78f, 1f);
    public Color colorHeroSelected = new Color(1f, 0.92f, 0.45f);
    public Color colorCreature = new Color(1f, 0.32f, 0.28f);
    [Tooltip("Taille des pions")]
    public float tokenSize = 0.8f;
    [Tooltip("Distance entre plusieurs pions sur une meme region")]
    public float tokenSpread = 0.34f;

    // Heros actuellement selectionne (mis en evidence)
    [HideInInspector] public string selectedHeroId;

    // Couleur de pion par heros, renseignee au demarrage depuis les fiches
    // HeroData (GameUIToolkit.Init). Repli sur colorHero si absente.
    [System.NonSerialized] public Dictionary<string, Color> heroColors = new Dictionary<string, Color>();

    public Color ColorForHero(string heroId) =>
        heroColors.TryGetValue(heroId, out Color c) ? c : colorHero;

    // Position ecran de chaque region, par id
    [System.NonSerialized] public Dictionary<string, Vector3> regionPositions = new Dictionary<string, Vector3>();

    // Etat partage utilise par les sous-classes de rendu
    internal Transform mapRoot;
    internal Sprite circleSprite;

    internal MapGraphRenderer graphRenderer;
    private MapLayoutSolver layoutSolver;
    private MapBackgroundRenderer backgroundRenderer;
    private MapTokenRenderer tokenRenderer;
    private MapCameraController cameraController;
    private MapInteraction interaction;

    private void EnsureSubComponents()
    {
        layoutSolver ??= new MapLayoutSolver(this);
        backgroundRenderer ??= new MapBackgroundRenderer(this);
        graphRenderer ??= new MapGraphRenderer(this);
        tokenRenderer ??= new MapTokenRenderer(this);
        cameraController ??= new MapCameraController(this);
        interaction ??= new MapInteraction(this);
    }

    // ---------- CONSTRUCTION ----------

    public void BuildMap(RegionData[] regions, string citadelleId)
    {
        Debug.Log("===== BUILD MAP =====");

        EnsureSubComponents();
        circleSprite = MapGraphRenderer.CreateCircleSprite();

        // Nettoyage
        foreach (Transform child in transform)
            DestroyImmediate(child.gameObject);

        mapRoot = transform;

        var byId = regions.Where(r => r != null && !string.IsNullOrEmpty(r.id))
                          .ToDictionary(r => r.id, r => r);

        layoutSolver.ComputeLayout(byId, citadelleId);

        // Les liaisons ne sont dessinees que dans l'editeur de carte
        // (MapEditorWindow) ; en jeu, seule l'illustration de la carte
        // (Assets/Art/Carte.png) montre les routes.
        foreach (var kv in byId)
            graphRenderer.CreateNode(kv.Value);

        cameraController.FrameToViewport();

        backgroundRenderer.CreateBackground();
    }

    // ---------- PIONS (heros / creatures) ----------

    public void RefreshTokens(GameState state, List<CreatureState> creatures)
    {
        EnsureSubComponents();
        tokenRenderer.RefreshTokens(state, creatures);
    }

    // ---------- SURBRILLANCE ----------

    public void HighlightReachable(HashSet<string> reachableIds)
    {
        EnsureSubComponents();
        interaction.HighlightReachable(reachableIds);
    }

    // ---------- CAMERA ----------

    public void FrameToViewport()
    {
        EnsureSubComponents();
        cameraController.FrameToViewport();
    }

    // ---------- INTERACTION ----------

    // Appele par RegionClickable quand une region est cliquee
    public System.Action<string> onRegionClicked;
    public void NotifyRegionClicked(string regionId) => onRegionClicked?.Invoke(regionId);
}
