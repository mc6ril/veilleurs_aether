using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// Le bandeau d'Aether (haut) : les crans de Cycles restants et les pions
// des Veilleurs positionnes dessus.
internal class AetherTrackPanel
{
    private readonly GameUIToolkit ui;

    private readonly VisualElement aetherBar;
    private readonly VisualElement aetherTrack;
    private readonly VisualElement aetherTokens;

    public AetherTrackPanel(GameUIToolkit ui)
    {
        this.ui = ui;

        aetherBar    = ui.root.Q<VisualElement>("aether-bar");
        aetherTrack  = ui.root.Q<VisualElement>("aether-track");
        aetherTokens = ui.root.Q<VisualElement>("aether-tokens");
    }

    public void ApplyDimensions()
    {
        if (aetherBar == null) return;
        aetherBar.style.width = Length.Percent(ui.aetherBarWidthPercent);
        aetherBar.style.top = ui.panelMargin;
    }

    public void Build()
    {
        aetherTrack.Clear();

        int maxC = ui.turns.cyclesPerDay;

        for (int i = 0; i < maxC; i++)
        {
            var c = new VisualElement();
            c.AddToClassList("aether-cell");

            var lbl = new Label((maxC - i).ToString());
            lbl.AddToClassList("aether-cell-label");
            c.Add(lbl);

            aetherTrack.Add(c);
        }
    }

    public void Refresh()
    {
        aetherTokens.Clear();

        int total = ui.turns.cyclesPerDay;
        var slotOccupancy = new Dictionary<int, int>();

        // Le heros selectionne est traite en dernier : quand plusieurs pions
        // se superposent au meme cran (cycles identiques), le sien reste
        // au-dessus et son halo de selection reste visible.
        var ordered = ui.state.heroes
            .Select((h, i) => (hero: h, index: i))
            .OrderBy(t => t.hero.heroId == ui.selectedHeroId ? 1 : 0);

        foreach (var (h, i) in ordered)
        {
            int remaining = h.cyclesRemaining;
            int slot = Mathf.Clamp(total - remaining, 0, total - 1);

            slotOccupancy.TryGetValue(slot, out int stackIndex);
            slotOccupancy[slot] = stackIndex + 1;

            var token = new VisualElement();
            token.AddToClassList("aether-token");
            token.style.backgroundColor = h.IsDown ? Color.gray : ui.HeroColorFor(i, h.heroId);

            // Position en pourcentage de la piste ; un leger decalage vertical
            // separe les pions qui partagent le meme cran.
            float pct = (slot + 0.5f) / total * 100f;
            token.style.left = Length.Percent(pct);
            token.style.top = stackIndex * 4f;

            if (h.heroId == ui.selectedHeroId)
                token.AddToClassList("aether-token-selected");

            aetherTokens.Add(token);
        }
    }
}
