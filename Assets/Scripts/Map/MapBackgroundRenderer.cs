using UnityEngine;

// Affiche l'illustration de fond, centree et mise a l'echelle.
public class MapBackgroundRenderer
{
    private readonly MapView view;

    public MapBackgroundRenderer(MapView view)
    {
        this.view = view;
    }

    public void CreateBackground()
    {
        Debug.Log(view.backgroundImage);

        if (view.backgroundImage == null)
        {
            Debug.LogError("Background NULL");
            return;
        }

        var go = new GameObject("MapBackground");
        go.transform.SetParent(view.mapRoot, false);
        go.transform.position = new Vector3(0f, 0f, 1f);   // derriere tout

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = view.backgroundImage;
        sr.color = new Color(1f, 1f, 1f, view.backgroundOpacity);
        sr.sortingOrder = -10;

        // Mise a l'echelle pour que l'image fasse backgroundWidth unites
        float spriteWidth = view.backgroundImage.bounds.size.x;
        if (spriteWidth > 0.001f)
        {
            float scale = view.backgroundWidth / spriteWidth;
            go.transform.localScale = Vector3.one * scale;
        }
    }
}
