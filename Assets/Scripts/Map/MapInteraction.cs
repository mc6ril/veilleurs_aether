using System.Collections.Generic;

// Gere le clic sur les regions et la surbrillance des regions accessibles.
public class MapInteraction
{
    private readonly MapView view;

    public MapInteraction(MapView view)
    {
        this.view = view;
    }

    // Met en evidence les regions accessibles depuis une position.
    public void HighlightReachable(HashSet<string> reachableIds)
    {
        foreach (var kv in view.graphRenderer.nodeObjects)
        {
            var sr = kv.Value.GetComponent<UnityEngine.SpriteRenderer>();
            if (sr == null) continue;

            UnityEngine.Color c = sr.color;
            bool reachable = reachableIds != null && reachableIds.Contains(kv.Key);
            c.a = reachable ? 1f : 0.55f;
            sr.color = c;
        }
    }
}

// Petit composant attache a chaque pastille : detecte le clic.
public class RegionClickable : UnityEngine.MonoBehaviour
{
    public string regionId;
    public MapView mapView;

    void OnMouseDown()
    {
        // Le clic Physics2D (OnMouseDown) est totalement independant de
        // l'UI Toolkit : sans ce garde-fou, cliquer un bouton pose par-dessus
        // une region declenche AUSSI un deplacement sur la region en dessous.
        if (GameUIToolkit.IsPointerOverUI()) return;
        if (mapView != null) mapView.NotifyRegionClicked(regionId);
    }
}
