using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Calcule la position de chaque region.
// Positions en anneaux : BFS depuis la Citadelle, puis repartition
// angulaire de chaque anneau autour du centre.
// Positions calculees par PLACEMENT PAR FORCES avec contrainte radiale.
//  - chaque noeud repousse tous les autres (evite les paquets)
//  - chaque liaison agit comme un ressort (rapproche les voisins)
//  - chaque noeud est attire vers le rayon de son anneau (BFS)
public class MapLayoutSolver
{
    private readonly MapView view;

    public MapLayoutSolver(MapView view)
    {
        this.view = view;
    }

    public void ComputeLayout(Dictionary<string, RegionData> byId, string citadelleId)
    {
        if (!byId.ContainsKey(citadelleId)) return;

        // Si les regions portent des positions explicites (mapX/mapY),
        // on les utilise telles quelles : elles correspondent a
        // l'illustration. Sinon, placement automatique par forces.
        bool hasManualPositions = byId.Values.Any(r =>
            r != null && (Mathf.Abs(r.mapX) > 0.01f || Mathf.Abs(r.mapY) > 0.01f));

        if (hasManualPositions)
        {
            foreach (var kv in byId)
            {
                if (kv.Value == null) continue;
                view.regionPositions[kv.Key] = new Vector3(kv.Value.mapX, kv.Value.mapY, 0f);
            }
            Debug.Log($"Carte : positions manuelles ({view.regionPositions.Count} regions). " +
                      "L'etirement horizontal est ignore.");
            return;
        }

        // --- 1) BFS : anneau de chaque region ---
        var ring = new Dictionary<string, int>();
        ring[citadelleId] = 0;
        var queue = new Queue<string>();
        queue.Enqueue(citadelleId);

        while (queue.Count > 0)
        {
            string cur = queue.Dequeue();
            foreach (var n in byId[cur].neighbors)
            {
                if (n == null || ring.ContainsKey(n.id)) continue;
                ring[n.id] = ring[cur] + 1;
                queue.Enqueue(n.id);
            }
        }

        var ids = ring.Keys.ToList();

        // --- 2) Positions initiales sur les anneaux ---
        var byRing = new Dictionary<int, List<string>>();
        foreach (var kv in ring)
        {
            if (!byRing.ContainsKey(kv.Value)) byRing[kv.Value] = new List<string>();
            byRing[kv.Value].Add(kv.Key);
        }

        var pos = new Dictionary<string, Vector2>();
        foreach (var kv in byRing)
        {
            int r = kv.Key;
            var list = kv.Value;
            list.Sort();

            for (int i = 0; i < list.Count; i++)
            {
                if (r == 0) { pos[list[i]] = Vector2.zero; continue; }
                float a = (2f * Mathf.PI * i) / list.Count + r * 0.5f;
                pos[list[i]] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r * view.ringSpacing);
            }
        }

        // --- 3) Simulation ---
        var vel = new Dictionary<string, Vector2>();
        foreach (string id in ids) vel[id] = Vector2.zero;
        var force = new Dictionary<string, Vector2>();

        for (int iter = 0; iter < view.layoutIterations; iter++)
        {
            foreach (string id in ids) force[id] = Vector2.zero;

            for (int i = 0; i < ids.Count; i++)
            {
                for (int j = i + 1; j < ids.Count; j++)
                {
                    Vector2 delta = pos[ids[i]] - pos[ids[j]];
                    float d2 = Mathf.Max(delta.sqrMagnitude, 0.01f);
                    float d = Mathf.Sqrt(d2);
                    Vector2 f = (delta / d) * (view.repulsion / d2);
                    force[ids[i]] += f;
                    force[ids[j]] -= f;
                }
            }

            foreach (string id in ids)
            {
                foreach (var n in byId[id].neighbors)
                {
                    if (n == null || !pos.ContainsKey(n.id)) continue;
                    if (string.CompareOrdinal(id, n.id) >= 0) continue;

                    Vector2 delta = pos[n.id] - pos[id];
                    float d = Mathf.Max(delta.magnitude, 0.01f);
                    Vector2 f = (delta / d) * (view.springStrength * (d - view.idealLinkLength));
                    force[id] += f;
                    force[n.id] -= f;
                }
            }

            foreach (string id in ids)
            {
                if (ring[id] == 0) { pos[id] = Vector2.zero; vel[id] = Vector2.zero; continue; }
                float target = ring[id] * view.ringSpacing;
                float d = Mathf.Max(pos[id].magnitude, 0.01f);
                force[id] += (pos[id] / d) * (view.radialStrength * (target - d));
            }

            foreach (string id in ids)
            {
                if (ring[id] == 0) continue;
                Vector2 v = Vector2.ClampMagnitude((vel[id] + force[id]) * view.damping, 0.3f);
                vel[id] = v;
                pos[id] += v;
            }
        }

        // Etirement horizontal : la zone d'affichage est bien plus large
        // que haute. Un graphe circulaire y laisse d'enormes vides.
        // On l'aplatit en ellipse pour epouser la forme de la zone.
        foreach (var kv in pos)
            view.regionPositions[kv.Key] = new Vector3(kv.Value.x * view.horizontalStretch, kv.Value.y, 0f);
    }
}
