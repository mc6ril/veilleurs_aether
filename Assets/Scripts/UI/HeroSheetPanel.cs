using UnityEngine;
using UnityEngine.UIElements;

// La fiche detaillee du Veilleur selectionne (portrait, stats, inventaire)
// et la navigation entre Veilleurs (fleches prev/next).
internal class HeroSheetPanel
{
    // Ratio largeur/hauteur de la maquette de fiche heros (HeroData.avatar).
    // La hauteur du panneau en decoule pour ne jamais deformer l'illustration.
    private const float HeroSheetAspect = 967f / 1699f;

    private readonly GameUIToolkit ui;

    private readonly VisualElement heroSheetPanel;
    private readonly Label heroSheetName, heroSheetClass, heroSheetAttack, heroSheetWillpower, heroSheetInventory;

    public HeroSheetPanel(GameUIToolkit ui)
    {
        this.ui = ui;

        heroSheetPanel     = ui.root.Q<VisualElement>("hero-sheet-panel");
        heroSheetName      = ui.root.Q<Label>("hero-sheet-name");
        heroSheetClass     = ui.root.Q<Label>("hero-sheet-class");
        heroSheetAttack    = ui.root.Q<Label>("hero-sheet-attack");
        heroSheetWillpower = ui.root.Q<Label>("hero-sheet-willpower");
        heroSheetInventory = ui.root.Q<Label>("hero-sheet-inventory");

        ui.root.Q<Button>("hero-sheet-prev").clicked += () => CycleHero(-1);
        ui.root.Q<Button>("hero-sheet-next").clicked += () => CycleHero(1);
    }

    public void ApplyDimensions()
    {
        if (heroSheetPanel == null) return;
        heroSheetPanel.style.width = ui.heroSheetWidth;
        heroSheetPanel.style.height = ui.heroSheetWidth * HeroSheetAspect;
        heroSheetPanel.style.left = ui.panelMargin;
    }

    // Fiche detaillee du Veilleur actuellement selectionne. Les fleches
    // de la fiche (hero-sheet-prev/next) permettent de changer de heros.
    public void Refresh()
    {
        HeroState h = ui.selectedHeroId != null ? ui.state.GetHero(ui.selectedHeroId) : null;
        HeroData data = ui.selectedHeroId != null ? ui.turns.GetHeroData(ui.selectedHeroId) : null;

        bool show = h != null && data != null;
        ui.Show(heroSheetPanel, show);
        if (!show) return;

        heroSheetName.text = data.displayName;
        heroSheetClass.text = data.className;
        heroSheetAttack.text = $"{data.attackPower}";
        heroSheetWillpower.text = $"{Mathf.Max(0, h.willpower)} / {data.startingWillpower}";

        ui.Show(heroSheetInventory, h.inventory.Count > 0);
        if (h.inventory.Count > 0) heroSheetInventory.text = $"◈{h.inventory.Count}";

        heroSheetPanel.style.backgroundImage = data.avatar != null
            ? new StyleBackground(data.avatar)
            : new StyleBackground(StyleKeyword.None);
    }

    // Passe au Veilleur suivant/precedent (ignore ceux tombes). Remplace
    // l'ancienne liste cliquable de heroes-panel : on cycle depuis la fiche.
    private void CycleHero(int direction)
    {
        if (ui.state.heroes.Count == 0) return;

        int idx = ui.state.heroes.FindIndex(hh => hh.heroId == ui.selectedHeroId);
        if (idx < 0) idx = 0;

        for (int step = 0; step < ui.state.heroes.Count; step++)
        {
            idx = (idx + direction + ui.state.heroes.Count) % ui.state.heroes.Count;
            if (!ui.state.heroes[idx].IsDown)
            {
                ui.selectedHeroId = ui.state.heroes[idx].heroId;
                ui.RefreshAll();
                return;
            }
        }
    }

    // Si le heros selectionne vient d'epuiser tous ses Cycles (deplacement,
    // combat...), inutile d'attendre un clic sur "Passer le tour" : on
    // avance directement sur le prochain qui peut encore agir.
    public void AdvanceIfSpent()
    {
        HeroState h = ui.selectedHeroId != null ? ui.state.GetHero(ui.selectedHeroId) : null;
        if (h != null && !ui.turns.CanHeroAct(h))
            SelectNextActingHero();
    }

    // Passe au prochain Veilleur qui peut encore agir aujourd'hui (vivant,
    // n'a pas passe, a de quoi depenser). Si personne ne peut plus agir,
    // la selection ne change pas (la nuit va tomber via CheckNightFalls).
    private void SelectNextActingHero()
    {
        if (ui.state.heroes.Count == 0) return;

        int idx = ui.state.heroes.FindIndex(h => h.heroId == ui.selectedHeroId);
        if (idx < 0) idx = 0;

        for (int step = 1; step <= ui.state.heroes.Count; step++)
        {
            HeroState candidate = ui.state.heroes[(idx + step) % ui.state.heroes.Count];
            if (ui.turns.CanHeroAct(candidate))
            {
                ui.selectedHeroId = candidate.heroId;
                return;
            }
        }
    }
}
