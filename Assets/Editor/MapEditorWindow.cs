using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// =====================================================================
// EDITEUR VISUEL DE LA CARTE
// Affiche l'illustration de fond (Assets/Art/Carte.png) et une pastille
// par RegionData, positionnee via mapX/mapY. On glisse les pastilles a la
// souris : la position (et les liaisons, en mode connexion) est ecrite
// directement dans les assets RegionData, sans jamais taper mapX/mapY a la main.
// Menu : Veilleurs > Map Editor.
// =====================================================================
public class MapEditorWindow : EditorWindow
{
    private const string RegionsFolder = "Assets/Resources/Regions";
    private const string FallbackCarteePath = "Assets/Art/Carte.png";
    private const string RegionsJsonPath = "Assets/Data/regions_import.json";

    private readonly List<RegionData> regions = new List<RegionData>();
    private readonly List<RegionImportDTO> availableTemplates = new List<RegionImportDTO>();
    private Texture2D backgroundTexture;
    private float backgroundWidthWorld = 30f;
    private MapView sceneMapView;

    private bool connectMode;
    private RegionData connectSource;
    private RegionData draggingRegion;
    private RegionData selectedRegion;
    private float backgroundOpacity = 0.4f;
    private bool showInspectorPanel = true;

    [MenuItem("Veilleurs/Map Editor")]
    public static void Open()
    {
        var window = GetWindow<MapEditorWindow>("Map Editor");
        window.minSize = new Vector2(560, 480);
        window.LoadData();
    }

    private void OnEnable()
    {
        LoadData();
        Undo.undoRedoPerformed += Repaint;
    }

    private void OnDisable()
    {
        Undo.undoRedoPerformed -= Repaint;
    }

    private void LoadData()
    {
        regions.Clear();
        foreach (string guid in AssetDatabase.FindAssets("t:RegionData", new[] { RegionsFolder }))
        {
            var region = AssetDatabase.LoadAssetAtPath<RegionData>(AssetDatabase.GUIDToAssetPath(guid));
            if (region != null) regions.Add(region);
        }

        // On lit le fond et l'echelle depuis le MapView de la scene ouverte,
        // pour que la conversion pixel <-> monde suive toujours les vraies
        // valeurs du jeu (si la scene n'est pas ouverte, repli sur Carte.png / 30).
        sceneMapView = FindAnyObjectByType<MapView>();
        if (sceneMapView != null && sceneMapView.backgroundImage != null)
        {
            backgroundTexture = sceneMapView.backgroundImage.texture;
            backgroundWidthWorld = sceneMapView.backgroundWidth;
        }
        else
        {
            backgroundTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(FallbackCarteePath);
            backgroundWidthWorld = 30f;
        }

        LoadTemplates();
        Repaint();
    }

    // Charge la liste des regions "connues" (celles du monde d'Avalon) depuis
    // regions_import.json, pour proposer un choix au clic droit plutot que de
    // taper un id a la main. Les noeuds de chemin (type Path) ne sont pas des
    // "lieux" nommes : on garde l'ajout libre pour ceux-la.
    private void LoadTemplates()
    {
        availableTemplates.Clear();
        var textAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(RegionsJsonPath);
        if (textAsset == null) return;

        var wrapper = JsonUtility.FromJson<RegionImportWrapper>(textAsset.text);
        if (wrapper?.regions == null) return;

        foreach (var dto in wrapper.regions)
        {
            if (dto.type != "Path")
                availableTemplates.Add(dto);
        }
    }

    private void OnGUI()
    {
        DrawToolbar();

        if (backgroundTexture == null)
        {
            EditorGUILayout.HelpBox(
                "Illustration de fond introuvable (ni MapView.backgroundImage dans la scene ouverte, ni " + FallbackCarteePath + ").",
                MessageType.Warning);
            return;
        }

        Rect mapRect = GetMapRect();
        HandleMapArea(mapRect);
        DrawInspectorPanel(mapRect);
        HandleKeyboardShortcuts();

        GUILayout.Label("Clic droit sur la carte : ajouter un noeud ici, ou supprimer le noeud sous la souris.", EditorStyles.miniLabel);
    }

    private void DrawToolbar()
    {
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            if (GUILayout.Button("Rafraichir", EditorStyles.toolbarButton, GUILayout.Width(80)))
                LoadData();

            if (GUILayout.Button("Enregistrer (Ctrl+S)", EditorStyles.toolbarButton, GUILayout.Width(140)))
                SaveAll();

            if (GUILayout.Button("Tout supprimer", EditorStyles.toolbarButton, GUILayout.Width(100)))
                DeleteAllRegions();

            GUILayout.FlexibleSpace();

            bool newConnectMode = GUILayout.Toggle(connectMode, "Mode connexion", EditorStyles.toolbarButton, GUILayout.Width(110));
            if (newConnectMode != connectMode)
            {
                connectMode = newConnectMode;
                connectSource = null;
            }

            GUILayout.Space(10);
            GUILayout.Label("opacite carte", EditorStyles.miniLabel, GUILayout.Width(70));
            backgroundOpacity = GUILayout.HorizontalSlider(backgroundOpacity, 0.1f, 1f, GUILayout.Width(80));

            GUILayout.Space(10);
            if (GUILayout.Button(showInspectorPanel ? "Masquer panneau ▶" : "◀ Afficher panneau", EditorStyles.toolbarButton, GUILayout.Width(140)))
                showInspectorPanel = !showInspectorPanel;
        }
    }

    // Rect de la carte, cale sur le vrai ratio de l'illustration (pas force
    // au carre) : sinon StretchToFill la deforme et le calcul pixel<->monde
    // (base sur une seule echelle, cf. RegionToScreen) devient faux.
    private Rect GetMapRect()
    {
        const float toolbarHeight = 20f;
        const float panelWidth = 230f;
        const float bottomLabelHeight = 18f;
        const float margin = 4f;

        float reservedForPanel = showInspectorPanel ? panelWidth + 8f : 0f;
        float availW = Mathf.Max(50f, position.width - reservedForPanel - margin * 2f);
        float availH = Mathf.Max(50f, position.height - toolbarHeight - bottomLabelHeight - margin * 2f);

        float texAspect = backgroundTexture != null
            ? (float)backgroundTexture.width / backgroundTexture.height
            : 1f;

        float w = availW;
        float h = w / texAspect;
        if (h > availH)
        {
            h = availH;
            w = h * texAspect;
        }

        return new Rect(margin, toolbarHeight + margin, w, h);
    }

    // ---------- Conversion pixel image <-> unite monde ----------
    // Meme formule que MapBackgroundRenderer : l'image est centree en (0,0)
    // et mise a l'echelle pour faire "backgroundWidthWorld" unites de LARGEUR.
    // La hauteur monde qui en decoule suit le ratio de l'image (PAS
    // backgroundWidthWorld sur les deux axes : l'image n'est pas carree) ;
    // sans ca, l'axe Y est distordu d'un facteur = ratio largeur/hauteur.
    // Le Y est inverse : en pixel, 0 = haut de l'image ; en monde, +Y = haut.
    private float WorldHeight => backgroundWidthWorld * backgroundTexture.height / backgroundTexture.width;

    private Vector2 WorldToPixel(float worldX, float worldY)
    {
        float px = (worldX / backgroundWidthWorld + 0.5f) * backgroundTexture.width;
        float py = (0.5f - worldY / WorldHeight) * backgroundTexture.height;
        return new Vector2(px, py);
    }

    private Vector2 PixelToWorld(float pixelX, float pixelY)
    {
        float wx = (pixelX / backgroundTexture.width - 0.5f) * backgroundWidthWorld;
        float wy = (0.5f - pixelY / backgroundTexture.height) * WorldHeight;
        return new Vector2(wx, wy);
    }

    private Vector2 RegionToScreen(RegionData r, Rect mapRect)
    {
        Vector2 pixel = WorldToPixel(r.mapX, r.mapY);
        float scale = mapRect.width / backgroundTexture.width;
        return new Vector2(mapRect.x + pixel.x * scale, mapRect.y + pixel.y * scale);
    }

    private void ScreenToWorld(Vector2 screenPos, Rect mapRect, out float worldX, out float worldY)
    {
        float scale = mapRect.width / backgroundTexture.width;
        float pixelX = (screenPos.x - mapRect.x) / scale;
        float pixelY = (screenPos.y - mapRect.y) / scale;
        Vector2 world = PixelToWorld(pixelX, pixelY);
        worldX = world.x;
        worldY = world.y;
    }

    private float DefaultClickRadius => sceneMapView != null ? sceneMapView.clickRadius : 0.5f;

    private float EffectiveClickRadius(RegionData r) => r.clickRadiusOverride > 0f ? r.clickRadiusOverride : DefaultClickRadius;

    // Convertit un rayon exprime en unites monde (ex: clickRadius) en pixels ecran,
    // avec la meme echelle que RegionToScreen.
    private float WorldRadiusToScreen(float worldRadius, Rect mapRect) => worldRadius * mapRect.width / backgroundWidthWorld;

    private float NodeRadius(RegionData r) => r.type == RegionData.RegionType.Path ? 6f : 10f;

    private Color NodeColor(RegionData r)
    {
        if (r.isCitadelle) return new Color(0.95f, 0.8f, 0.3f);
        switch (r.type)
        {
            case RegionData.RegionType.Path: return new Color(0.6f, 0.6f, 0.65f);
            case RegionData.RegionType.Start: return new Color(0.4f, 0.9f, 0.55f);
            case RegionData.RegionType.Corrupted: return new Color(0.95f, 0.45f, 0.25f);
            case RegionData.RegionType.Ruins: return new Color(0.65f, 0.55f, 0.85f);
            default: return new Color(0.5f, 0.75f, 1f);
        }
    }

    private void HandleMapArea(Rect mapRect)
    {
        Color prevColor = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, backgroundOpacity);
        GUI.DrawTexture(mapRect, backgroundTexture, ScaleMode.StretchToFill);
        GUI.color = prevColor;

        Handles.BeginGUI();

        // Liaisons (une ligne par paire) : visibles uniquement ici, dans l'editeur
        // de carte. En jeu, seule l'illustration de fond montre les routes.
        // Un contour sombre epais d'abord, puis la ligne claire par-dessus :
        // reste lisible quelle que soit la couleur de l'illustration en dessous.
        var drawn = new HashSet<string>();
        foreach (var a in regions)
        {
            foreach (var b in a.neighbors)
            {
                if (b == null) continue;
                string key = string.CompareOrdinal(a.id, b.id) < 0 ? a.id + "|" + b.id : b.id + "|" + a.id;
                if (!drawn.Add(key)) continue;

                Vector2 pa = RegionToScreen(a, mapRect);
                Vector2 pb = RegionToScreen(b, mapRect);

                Handles.color = new Color(0f, 0f, 0f, 0.9f);
                Handles.DrawLine(pa, pb, 13f);

                Handles.color = new Color(0.95f, 0.1f, 0.1f, 1f);
                Handles.DrawLine(pa, pb, 8f);
            }
        }

        // Surbrillance des routes du noeud selectionne : par-dessus tout le reste,
        // en blanc epais, pour verifier d'un coup d'oeil ce qui est relie a quoi.
        if (selectedRegion != null)
        {
            Vector2 selPos = RegionToScreen(selectedRegion, mapRect);
            foreach (var n in selectedRegion.neighbors)
            {
                if (n == null) continue;
                Handles.color = Color.white;
                Handles.DrawLine(selPos, RegionToScreen(n, mapRect), 10f);
            }
        }

        // Pastilles
        foreach (var r in regions)
        {
            Vector2 screenPos = RegionToScreen(r, mapRect);
            float radius = NodeRadius(r);
            bool isSelected = r == selectedRegion || r == connectSource;

            // Zone cliquable reelle (CircleCollider2D en jeu), visible seulement
            // pour le noeud selectionne afin de ne pas surcharger la vue.
            if (r == selectedRegion)
            {
                Handles.color = new Color(0.3f, 0.9f, 1f, 0.5f);
                Handles.DrawWireDisc(screenPos, Vector3.forward, WorldRadiusToScreen(EffectiveClickRadius(r), mapRect));
            }

            Handles.color = NodeColor(r);
            Handles.DrawSolidDisc(screenPos, Vector3.forward, radius);

            Handles.color = isSelected ? Color.yellow : new Color(0f, 0f, 0f, 0.85f);
            Handles.DrawWireDisc(screenPos, Vector3.forward, radius + (isSelected ? 2f : 0f));

            if (string.IsNullOrEmpty(r.displayName))
                GUI.Label(new Rect(screenPos.x + radius + 2f, screenPos.y - 8f, 140f, 16f), r.id, EditorStyles.miniLabel);
        }

        Handles.EndGUI();

        HandleMouseEvents(mapRect);
    }

    private void HandleMouseEvents(Rect mapRect)
    {
        Event e = Event.current;
        bool inside = mapRect.Contains(e.mousePosition);
        if (!inside && e.type != EventType.MouseUp && e.type != EventType.MouseDrag) return;

        switch (e.type)
        {
            case EventType.MouseDown:
                if (!inside) break;
                if (e.button == 1)
                {
                    ShowContextMenu(e.mousePosition, mapRect);
                    e.Use();
                    break;
                }
                RegionData hit = HitTest(e.mousePosition, mapRect);
                if (connectMode)
                {
                    if (hit == null) connectSource = null;
                    else if (connectSource == null) connectSource = hit;
                    else if (connectSource == hit) connectSource = null;
                    else { ToggleLink(connectSource, hit); connectSource = hit; }
                }
                else
                {
                    draggingRegion = hit;
                    selectedRegion = hit ?? selectedRegion;
                }
                Repaint();
                e.Use();
                break;

            case EventType.MouseDrag:
                if (!connectMode && draggingRegion != null)
                {
                    Vector2 clamped = new Vector2(
                        Mathf.Clamp(e.mousePosition.x, mapRect.xMin, mapRect.xMax),
                        Mathf.Clamp(e.mousePosition.y, mapRect.yMin, mapRect.yMax));
                    ScreenToWorld(clamped, mapRect, out float wx, out float wy);

                    Undo.RecordObject(draggingRegion, "Deplacer region");
                    draggingRegion.mapX = wx;
                    draggingRegion.mapY = wy;
                    EditorUtility.SetDirty(draggingRegion);
                    Repaint();
                    e.Use();
                }
                break;

            case EventType.MouseUp:
                if (draggingRegion != null)
                {
                    draggingRegion = null;
                    AssetDatabase.SaveAssets();
                    e.Use();
                }
                break;
        }
    }

    private RegionData HitTest(Vector2 screenPos, Rect mapRect)
    {
        // Priorite au plus PETIT rayon parmi les noeuds touches (pas au plus proche) :
        // un point de chemin colle contre une grosse pastille de region doit rester
        // cliquable, meme si le centre de la region est techniquement plus proche.
        RegionData best = null;
        float bestRadius = float.MaxValue;
        foreach (var r in regions)
        {
            float radius = NodeRadius(r) + 4f; // marge de tolerance au clic
            float d = Vector2.Distance(RegionToScreen(r, mapRect), screenPos);
            if (d <= radius && radius < bestRadius)
            {
                best = r;
                bestRadius = radius;
            }
        }
        return best;
    }

    private void ShowContextMenu(Vector2 screenPos, Rect mapRect)
    {
        ScreenToWorld(screenPos, mapRect, out float worldX, out float worldY);
        RegionData hit = HitTest(screenPos, mapRect);

        var menu = new GenericMenu();

        var placedIds = new HashSet<string>(regions.Select(r => r.id));
        var missingTemplates = availableTemplates.Where(t => !placedIds.Contains(t.id)).ToList();

        if (missingTemplates.Count > 0)
        {
            foreach (var template in missingTemplates)
            {
                RegionImportDTO captured = template; // copie locale pour la closure
                menu.AddItem(new GUIContent($"Ajouter une region/{captured.displayName}"), false,
                    () => CreateRegionFromTemplate(captured, worldX, worldY));
            }
        }
        else
        {
            menu.AddDisabledItem(new GUIContent("Ajouter une region/(toutes deja placees)"));
        }

        menu.AddItem(new GUIContent("Ajouter une region/Region personnalisee..."), false,
            () => CreateRegion(worldX, worldY, RegionData.RegionType.Wild));

        menu.AddItem(new GUIContent("Ajouter un point de chemin ici"), false,
            () => CreateRegion(worldX, worldY, RegionData.RegionType.Path));

        if (hit != null)
        {
            menu.AddSeparator("");
            string label = string.IsNullOrEmpty(hit.displayName) ? hit.id : hit.displayName;
            menu.AddItem(new GUIContent($"Supprimer '{label}'"), false, () => DeleteRegion(hit));
        }

        menu.ShowAsContext();
    }

    // Cree une region a partir d'un modele connu (regions_import.json) :
    // id/displayName/type/objets/creatures deja corrects, il ne reste
    // qu'a placer et relier.
    private void CreateRegionFromTemplate(RegionImportDTO template, float worldX, float worldY)
    {
        if (regions.Any(r => r.id == template.id)) return; // deja placee, garde-fou

        var region = ScriptableObject.CreateInstance<RegionData>();
        region.id = template.id;
        region.displayName = template.displayName;
        region.type = System.Enum.TryParse(template.type, out RegionData.RegionType t) ? t : RegionData.RegionType.Wild;
        region.entryCost = template.entryCost;
        region.isCitadelle = template.isCitadelle;
        region.isFaille = template.isFaille;
        region.containsItemIds = template.containsItemIds ?? new List<string>();
        region.spawnCreatureIds = template.spawnCreatureIds ?? new List<string>();
        region.mapX = worldX;
        region.mapY = worldY;

        EnsureFolder(RegionsFolder);
        AssetDatabase.CreateAsset(region, $"{RegionsFolder}/Region_{template.id}.asset");
        AssetDatabase.SaveAssets();

        regions.Add(region);
        selectedRegion = region;
        Repaint();
    }

    // Cree un nouveau RegionData a la position donnee (unites monde) et l'ajoute
    // immediatement au dossier des regions, comme le ferait RegionImporter.
    private void CreateRegion(float worldX, float worldY, RegionData.RegionType type)
    {
        string prefix = type == RegionData.RegionType.Path ? "nouveau_chemin" : "nouvelle_region";
        int n = 1;
        string id;
        do { id = $"{prefix}_{n}"; n++; } while (regions.Any(r => r.id == id));

        var region = ScriptableObject.CreateInstance<RegionData>();
        region.id = id;
        region.displayName = type == RegionData.RegionType.Path ? "" : "Nouvelle region";
        region.type = type;
        region.mapX = worldX;
        region.mapY = worldY;

        EnsureFolder(RegionsFolder);
        AssetDatabase.CreateAsset(region, $"{RegionsFolder}/Region_{id}.asset");
        AssetDatabase.SaveAssets();

        regions.Add(region);
        selectedRegion = region;
        Repaint();
    }

    private void DeleteRegion(RegionData region)
    {
        string label = string.IsNullOrEmpty(region.displayName) ? region.id : region.displayName;
        if (!EditorUtility.DisplayDialog("Supprimer ce noeud ?",
            $"Supprimer '{label}' et retirer toutes ses liaisons ? L'asset sera deplace vers la corbeille.",
            "Supprimer", "Annuler"))
            return;

        foreach (var r in regions)
        {
            if (r != region && r.neighbors.Remove(region))
                EditorUtility.SetDirty(r);
        }

        AssetDatabase.MoveAssetToTrash(AssetDatabase.GetAssetPath(region));
        regions.Remove(region);

        if (selectedRegion == region) selectedRegion = null;
        if (connectSource == region) connectSource = null;
        if (draggingRegion == region) draggingRegion = null;

        AssetDatabase.SaveAssets();
        Repaint();
    }

    private void DeleteAllRegions()
    {
        if (regions.Count == 0) return;

        if (!EditorUtility.DisplayDialog("Tout supprimer ?",
            $"Supprimer les {regions.Count} noeuds existants (regions + chemins) ? Les assets seront deplaces vers la corbeille.",
            "Tout supprimer", "Annuler"))
            return;

        foreach (var r in regions.ToList())
            AssetDatabase.MoveAssetToTrash(AssetDatabase.GetAssetPath(r));

        regions.Clear();
        selectedRegion = null;
        connectSource = null;
        draggingRegion = null;

        AssetDatabase.SaveAssets();
        Repaint();
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
        string leaf = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }

    private void ToggleLink(RegionData a, RegionData b)
    {
        Undo.RecordObject(a, "Modifier liaisons");
        Undo.RecordObject(b, "Modifier liaisons");

        if (a.neighbors.Contains(b))
        {
            a.neighbors.Remove(b);
            b.neighbors.Remove(a);
        }
        else
        {
            a.neighbors.Add(b);
            b.neighbors.Add(a);
        }

        EditorUtility.SetDirty(a);
        EditorUtility.SetDirty(b);
        AssetDatabase.SaveAssets();
    }

    private void DrawInspectorPanel(Rect mapRect)
    {
        if (!showInspectorPanel) return;

        Rect panelRect = new Rect(mapRect.xMax + 8f, mapRect.y, position.width - mapRect.xMax - 12f, mapRect.height);
        GUILayout.BeginArea(panelRect);

        if (connectMode)
        {
            EditorGUILayout.HelpBox(
                connectSource == null
                    ? "Clique une premiere pastille."
                    : "Clique une seconde pastille pour creer/retirer la liaison.",
                MessageType.Info);
        }

        if (selectedRegion == null)
        {
            GUILayout.Label("Clique une pastille pour l'editer.", EditorStyles.wordWrappedLabel);
        }
        else
        {
            string title = string.IsNullOrEmpty(selectedRegion.displayName) ? selectedRegion.id : selectedRegion.displayName;
            GUILayout.Label(title, EditorStyles.boldLabel);
            GUILayout.Space(4);

            EditorGUI.BeginChangeCheck();
            string newId = EditorGUILayout.TextField("id", selectedRegion.id);
            string newDisplayName = EditorGUILayout.TextField("nom affiche", selectedRegion.displayName);
            var newType = (RegionData.RegionType)EditorGUILayout.EnumPopup("type", selectedRegion.type);
            bool newIsCitadelle = EditorGUILayout.Toggle("est la Citadelle", selectedRegion.isCitadelle);
            bool newIsFaille = EditorGUILayout.Toggle("est une Faille", selectedRegion.isFaille);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(selectedRegion, "Modifier region");
                selectedRegion.id = newId;
                selectedRegion.displayName = newDisplayName;
                selectedRegion.type = newType;
                selectedRegion.isCitadelle = newIsCitadelle;
                selectedRegion.isFaille = newIsFaille;
                EditorUtility.SetDirty(selectedRegion);
            }

            GUILayout.Space(6);

            EditorGUI.BeginChangeCheck();
            float mx = EditorGUILayout.FloatField("mapX", selectedRegion.mapX);
            float my = EditorGUILayout.FloatField("mapY", selectedRegion.mapY);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(selectedRegion, "Modifier position");
                selectedRegion.mapX = mx;
                selectedRegion.mapY = my;
                EditorUtility.SetDirty(selectedRegion);
            }

            GUILayout.Space(10);
            GUILayout.Label("Zone cliquable (cercle cyan sur la carte)", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            float newRadius = EditorGUILayout.FloatField("rayon (0 = defaut)", selectedRegion.clickRadiusOverride);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(selectedRegion, "Modifier rayon de clic");
                selectedRegion.clickRadiusOverride = Mathf.Max(0f, newRadius);
                EditorUtility.SetDirty(selectedRegion);
            }
            GUILayout.Label($"rayon effectif : {EffectiveClickRadius(selectedRegion):0.00} (defaut : {DefaultClickRadius:0.00})", EditorStyles.miniLabel);

            GUILayout.Space(10);
            GUILayout.Label($"Voisins ({selectedRegion.neighbors.Count})", EditorStyles.boldLabel);
            foreach (var n in selectedRegion.neighbors.ToList())
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(string.IsNullOrEmpty(n.displayName) ? n.id : n.displayName);
                if (GUILayout.Button("x", GUILayout.Width(20)))
                    ToggleLink(selectedRegion, n);
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(14);
            GUI.color = new Color(1f, 0.55f, 0.5f);
            if (GUILayout.Button("Supprimer ce noeud"))
                DeleteRegion(selectedRegion);
            GUI.color = Color.white;
        }

        GUILayout.EndArea();
    }

    private void HandleKeyboardShortcuts()
    {
        Event e = Event.current;
        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.S && (e.control || e.command))
        {
            SaveAll();
            e.Use();
        }
    }

    private void SaveAll()
    {
        AssetDatabase.SaveAssets();
        ShowNotification(new GUIContent("Regions enregistrees"));
    }
}
