using System.Collections.Generic;
using UnityEngine;

// Dessine et rafraichit les pions (heros / creatures) sur la carte.
public class MapTokenRenderer
{
    private readonly MapView view;
    private readonly List<GameObject> tokenObjects = new List<GameObject>();

    public MapTokenRenderer(MapView view)
    {
        this.view = view;
    }

    // Redessine tous les pions selon l'etat courant.
    public void RefreshTokens(GameState state, List<CreatureState> creatures)
    {
        foreach (var t in tokenObjects) if (t != null) Object.Destroy(t);
        tokenObjects.Clear();

        var occupancy = new Dictionary<string, int>();

        // Creatures d'abord (dessous), heros ensuite (dessus)
        foreach (var c in creatures)
        {
            if (c.IsDown) continue;
            Vector3 p = TokenPosition(c.currentRegionId, occupancy);
            MakeToken(p, view.colorCreature, c.displayName, view.tokenSize * 0.95f, false);
        }

        foreach (var h in state.heroes)
        {
            if (h.IsDown) continue;
            bool isSel = h.heroId == view.selectedHeroId;
            Vector3 p = TokenPosition(h.currentRegionId, occupancy);
            Color heroColor = view.ColorForHero(h.heroId);
            MakeToken(p, heroColor, h.heroId, view.tokenSize, isSel, isSel ? view.colorHeroSelected : heroColor);
        }
    }

    private Vector3 TokenPosition(string regionId, Dictionary<string, int> occupancy)
    {
        if (!view.regionPositions.ContainsKey(regionId)) return Vector3.zero;

        if (!occupancy.ContainsKey(regionId)) occupancy[regionId] = 0;
        int index = occupancy[regionId]++;

        // Premier pion au centre, les suivants en couronne autour
        float dist = index == 0 ? 0f : view.tokenSpread;
        float angle = (index - 1) * 1.15f;

        Vector3 offset = index == 0
            ? new Vector3(0f, 0f, -0.2f)
            : new Vector3(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist, -0.2f);

        return view.regionPositions[regionId] + offset;
    }

    // Un pion = un cercle sombre (bordure) + un cercle colore par-dessus.
    // La bordure le detache du fond et des pastilles de region.
    // 'haloColor' est le halo de selection : distinct de 'color' (l'identite
    // du heros) pour que la couleur du pion reste visible meme selectionne.
    private void MakeToken(Vector3 pos, Color color, string label, float size, bool highlighted, Color? haloColor = null)
    {
        // Bordure
        var border = new GameObject($"TokenBorder_{label}");
        border.transform.SetParent(view.mapRoot, false);
        border.transform.position = pos + new Vector3(0, 0, 0.01f);
        border.transform.localScale = Vector3.one * (size * 1.42f);

        var bsr = border.AddComponent<SpriteRenderer>();
        bsr.sprite = view.circleSprite;
        bsr.color = new Color(0.03f, 0.04f, 0.07f, 0.96f);
        bsr.sortingOrder = 4;
        tokenObjects.Add(border);

        // Halo pour le heros selectionne
        if (highlighted)
        {
            var halo = new GameObject($"TokenHalo_{label}");
            halo.transform.SetParent(view.mapRoot, false);
            halo.transform.position = pos + new Vector3(0, 0, 0.02f);
            halo.transform.localScale = Vector3.one * (size * 2.1f);

            Color halo2 = haloColor ?? color;
            var hsr = halo.AddComponent<SpriteRenderer>();
            hsr.sprite = view.circleSprite;
            hsr.color = new Color(halo2.r, halo2.g, halo2.b, 0.28f);
            hsr.sortingOrder = 3;
            tokenObjects.Add(halo);
        }

        // Pion
        var go = new GameObject($"Token_{label}");
        go.transform.SetParent(view.mapRoot, false);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * size;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = view.circleSprite;
        sr.color = color;
        sr.sortingOrder = 5;
        tokenObjects.Add(go);
    }
}
