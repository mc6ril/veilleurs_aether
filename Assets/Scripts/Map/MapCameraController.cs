using UnityEngine;

// Cadre la camera sur l'illustration de fond (s'il y en a une), sinon
// sur les bornes du graphe de noeuds (mode placeholder, sans image).
public class MapCameraController
{
    private readonly MapView view;

    public MapCameraController(MapView view)
    {
        this.view = view;
    }

    public void FrameToViewport()
    {
        if (Camera.main == null) return;

        float minX, maxX, minY, maxY;

        // Avec une illustration, le cadrage colle a SES bornes uniquement :
        // le graphe de noeuds (placeholder, pas calibre sur l'image) ne
        // doit plus jamais forcer un dezoom qui la retrecit a l'ecran.
        if (view.backgroundImage != null)
        {
            float halfW = view.backgroundWidth * 0.5f;
            float spriteAspect = view.backgroundImage.bounds.size.y / view.backgroundImage.bounds.size.x;
            float halfH = halfW * spriteAspect;

            minX = -halfW; maxX = halfW;
            minY = -halfH; maxY = halfH;
        }
        else
        {
            if (view.regionPositions.Count == 0) return;

            minX = float.MaxValue; maxX = float.MinValue;
            minY = float.MaxValue; maxY = float.MinValue;

            foreach (var p in view.regionPositions.Values)
            {
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.y < minY) minY = p.y;
                if (p.y > maxY) maxY = p.y;
            }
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
