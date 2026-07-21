using System.Collections.Generic;
using UnityEngine;

// Dessine le graphe de la carte : liaisons, pastilles de region et etiquettes.
public class MapGraphRenderer
{
    private readonly MapView view;
    internal readonly Dictionary<string, GameObject> nodeObjects = new Dictionary<string, GameObject>();

    public MapGraphRenderer(MapView view)
    {
        this.view = view;
    }

    public void DrawLinks(Dictionary<string, RegionData> byId)
    {
        var drawn = new HashSet<string>();

        foreach (var kv in byId)
        {
            RegionData a = kv.Value;
            if (!view.regionPositions.ContainsKey(a.id)) continue;

            foreach (var b in a.neighbors)
            {
                if (b == null || !view.regionPositions.ContainsKey(b.id)) continue;

                // Une seule ligne par paire
                string key = string.CompareOrdinal(a.id, b.id) < 0
                    ? a.id + "|" + b.id : b.id + "|" + a.id;
                if (drawn.Contains(key)) continue;
                drawn.Add(key);

                var go = new GameObject($"Link_{key}");
                go.transform.SetParent(view.mapRoot, false);

                var lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = 2;
                lr.SetPosition(0, view.regionPositions[a.id]);
                lr.SetPosition(1, view.regionPositions[b.id]);
                lr.startWidth = view.linkWidth;
                lr.endWidth = view.linkWidth;
                lr.material = new Material(Shader.Find("Sprites/Default"));
                Color lc = view.colorLink;
                if (view.backgroundImage != null && view.subtleOverlay)
                    lc.a = view.linkOpacityOnImage;
                lr.startColor = lc;
                lr.endColor = lc;
                lr.sortingOrder = -1;
            }
        }
    }

    public void CreateNode(RegionData region)
    {
        if (!view.regionPositions.ContainsKey(region.id)) return;

        bool isPath = region.type == RegionData.RegionType.Path;

        var go = new GameObject($"Region_{region.id}");
        go.transform.SetParent(view.mapRoot, false);
        go.transform.position = view.regionPositions[region.id];

        var sr = go.AddComponent<SpriteRenderer>();
        Color nodeColor = ColorFor(region);
        if (view.backgroundImage != null && view.subtleOverlay)
            nodeColor.a = view.nodeOpacityOnImage;
        sr.color = nodeColor;
        sr.sortingOrder = 0;

        float size = isPath ? view.pathNodeSize : view.nodeSize;
        go.transform.localScale = Vector3.one * size;

        // Collider pour le clic : rayon en unites monde, decouple de la taille
        // visuelle (sinon les pastilles de chemin, minuscules, sont injouables).
        // clickRadiusOverride permet d'elargir/reduire la zone au cas par cas.
        float effectiveClickRadius = region.clickRadiusOverride > 0f ? region.clickRadiusOverride : view.clickRadius;
        var col = go.AddComponent<CircleCollider2D>();
        col.radius = Mathf.Max(0.5f, effectiveClickRadius / size);

        // Le composant qui saura quelle region a ete cliquee
        var click = go.AddComponent<RegionClickable>();
        click.regionId = region.id;
        click.mapView = view;

        nodeObjects[region.id] = go;

        // Etiquette pour les lieux nommes
        bool showLabel = !isPath
                      && !string.IsNullOrEmpty(region.displayName)
                      && !(view.backgroundImage != null && view.hideLabelsOnImage);

        if (showLabel)
            CreateLabel(region.displayName, view.regionPositions[region.id] + Vector3.up * (size * 0.9f));
    }

    private void CreateLabel(string text, Vector3 pos)
    {
        var go = new GameObject($"Label_{text}");
        go.transform.SetParent(view.mapRoot, false);
        go.transform.position = pos;

        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.fontSize = 64;                    // plus net
        tm.characterSize = 0.05f;
        tm.anchor = TextAnchor.LowerCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = new Color(0.95f, 0.93f, 0.85f);
        tm.fontStyle = FontStyle.Bold;
        go.GetComponent<MeshRenderer>().sortingOrder = 10;
    }

    private Color ColorFor(RegionData r)
    {
        if (r.isCitadelle) return view.colorCitadelle;
        switch (r.type)
        {
            case RegionData.RegionType.Path:      return view.colorPath;
            case RegionData.RegionType.Start:     return view.colorStart;
            case RegionData.RegionType.Ruins:     return view.colorRuins;
            case RegionData.RegionType.Corrupted: return view.colorCorrupted;
            default:                              return view.colorDefault;
        }
    }

    // Genere un sprite circulaire par code (pas d'asset requis)
    public static Sprite CreateCircleSprite(int resolution = 128)
    {
        var tex = new Texture2D(resolution, resolution);
        float r = resolution / 2f;
        Vector2 center = new Vector2(r, r);

        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                // bord adouci
                float alpha = Mathf.Clamp01((r - d) / 2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;

        return Sprite.Create(tex, new Rect(0, 0, resolution, resolution),
                             new Vector2(0.5f, 0.5f), resolution);
    }
}
