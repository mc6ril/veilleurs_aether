using UnityEngine;
using UnityEngine.UIElements;

// Le marqueur de Rouille sur la piste 1-12 dessinee dans l'illustration
// de fond (Assets/Art/Carte.png) : le decor (cercles, numeros) est deja
// dans l'image, on ne pose ici que le marqueur du niveau courant et des
// pastilles pour les niveaux porteurs d'un evenement scenarise.
internal class RustTrackPanel
{
    private readonly GameUIToolkit ui;

    private readonly VisualElement rustMarker;
    private readonly VisualElement rustEvents;

    public RustTrackPanel(GameUIToolkit ui)
    {
        this.ui = ui;

        rustMarker = ui.root.Q<VisualElement>("rust-marker");
        rustEvents = ui.root.Q<VisualElement>("rust-events");

        // Purement decoratifs : ne doivent jamais intercepter un clic sur la carte.
        if (rustMarker != null) rustMarker.pickingMode = PickingMode.Ignore;
        if (rustEvents != null) rustEvents.pickingMode = PickingMode.Ignore;
    }

    // Reperes exprimes en % de l'illustration (ui.mapScreenRect), pas de
    // l'ecran entier : la carte n'occupe pas forcement tout l'ecran.
    public void ApplyDimensions()
    {
        if (rustMarker == null) return;
        rustMarker.style.left = ui.MapPercentXToPanel(ui.rustTrackXPercent);
    }

    public void Refresh()
    {
        int max = ui.state.rustLossThreshold;
        int cur = Mathf.Clamp(ui.state.rustLevel, 0, max);

        rustMarker.style.top = ui.MapPercentYToPanel(LevelToYPercent(cur, max));

        rustMarker.RemoveFromClassList("rust-marker-critical");
        rustMarker.RemoveFromClassList("rust-marker-final");
        if (cur >= max)
            rustMarker.AddToClassList("rust-marker-final");
        else if (cur > max * 0.66f)
            rustMarker.AddToClassList("rust-marker-critical");

        rustEvents.Clear();
        if (ui.turns.eventEngine == null) return;

        float x = ui.MapPercentXToPanel(ui.rustTrackXPercent);
        for (int level = 1; level <= max; level++)
        {
            if (!ui.turns.eventEngine.HasRustEventAt(level)) continue;

            var dot = new VisualElement();
            dot.AddToClassList("rust-event-dot");
            dot.style.left = x;
            dot.style.top = ui.MapPercentYToPanel(LevelToYPercent(level, max));
            rustEvents.Add(dot);
        }
    }

    // Le niveau 1 tombe sur le cercle du bas de la piste, le niveau 'max'
    // sur le cercle du haut ; les niveaux intermediaires sont interpoles.
    private float LevelToYPercent(float level, int max)
    {
        if (max <= 1) return ui.rustTrackBottomYPercent;
        float t = (level - 1f) / (max - 1f);
        return Mathf.Lerp(ui.rustTrackBottomYPercent, ui.rustTrackTopYPercent, t);
    }
}
