using UnityEngine;

// Cadre la camera sur les bornes reelles du graphe.
// La camera dessine dans un VIEWPORT reduit (defini par GameUI) :
// on cadre donc sur le ratio de ce viewport, pas sur l'ecran entier.
// Resultat : aucun element d'interface ne peut masquer la carte.
public class MapCameraController
{
    private readonly MapView view;

    public MapCameraController(MapView view)
    {
        this.view = view;
    }

    public void FrameToViewport()
    {
        if (view.regionPositions.Count == 0 || Camera.main == null) return;

        float minX = float.MaxValue, maxX = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;

        foreach (var p in view.regionPositions.Values)
        {
            if (p.x < minX) minX = p.x;
            if (p.x > maxX) maxX = p.x;
            if (p.y < minY) minY = p.y;
            if (p.y > maxY) maxY = p.y;
        }

        // L'illustration est centree en (0,0) : on s'assure que le cadrage
        // couvre toute son etendue, pas seulement les noeuds du graphe
        // (sinon l'image deborde du cadre et ses bords sont inaccessibles).
        if (view.backgroundImage != null)
        {
            float halfW = view.backgroundWidth * 0.5f;
            float spriteAspect = view.backgroundImage.bounds.size.y / view.backgroundImage.bounds.size.x;
            float halfH = halfW * spriteAspect;

            minX = Mathf.Min(minX, -halfW);
            maxX = Mathf.Max(maxX, halfW);
            minY = Mathf.Min(minY, -halfH);
            maxY = Mathf.Max(maxY, halfH);
        }

        float graphW = maxX - minX;
        float graphH = maxY - minY;
        float cx = (minX + maxX) * 0.5f;
        float cy = (minY + maxY) * 0.5f;

        Camera.main.orthographic = true;

        // pixelWidth/pixelHeight donnent la taille REELLE de rendu
        // de la camera (viewport applique). Plus fiable que .aspect.
        float pw = Camera.main.pixelWidth;
        float ph = Camera.main.pixelHeight;
        float aspect = (ph > 1f) ? pw / ph : Camera.main.aspect;
        if (aspect <= 0.01f) aspect = 16f / 9f;

        float needH = (graphH * 0.5f) * view.cameraMargin;
        float needW = (graphW * 0.5f) * view.cameraMargin / aspect;

        Camera.main.orthographicSize = Mathf.Max(needH, needW);
        Camera.main.transform.position = new Vector3(cx, cy, -10f);
        Camera.main.backgroundColor = view.backgroundColor;
    }
}
