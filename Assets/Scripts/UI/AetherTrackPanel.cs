using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// Les pions des Veilleurs sur les 6 cercles d'Aether dessines dans
// l'illustration de fond (Assets/Art/Carte.png) : le decor (cercles,
// numeros) est deja dans l'image, on ne pose ici que les pions.
internal class AetherTrackPanel
{
    private readonly GameUIToolkit ui;
    private readonly VisualElement aetherTokens;

    public AetherTrackPanel(GameUIToolkit ui)
    {
        this.ui = ui;
        aetherTokens = ui.root.Q<VisualElement>("aether-tokens");
        // Purement decoratif : ne doit jamais intercepter un clic sur la carte.
        if (aetherTokens != null) aetherTokens.pickingMode = PickingMode.Ignore;
    }

    // Le conteneur des pions est cale pour que sa case i (sur 6, cf.
    // Refresh) tombe pile sur le centre du i-eme cercle de l'illustration :
    // les bords du conteneur depassent donc legerement des cercles 1 et 6.
    // Reperes exprimes en % de l'illustration (ui.mapScreenRect), pas de
    // l'ecran entier : la carte n'occupe pas forcement tout l'ecran.
    public void ApplyDimensions()
    {
        if (aetherTokens == null) return;

        float x1 = ui.aetherRowX1Percent;
        float x6 = ui.aetherRowX6Percent;
        float widthPercent = (x6 - x1) / (5f / 6f);
        float leftPercent = x1 - widthPercent / 6f * 0.5f;

        aetherTokens.style.left = ui.MapPercentXToPanel(leftPercent);
        aetherTokens.style.width = ui.MapPercentWidthToPanel(widthPercent);
        aetherTokens.style.top = ui.MapPercentYToPanel(ui.aetherRowYPercent);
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
