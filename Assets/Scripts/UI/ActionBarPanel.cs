using UnityEngine.UIElements;

// Le bandeau du bas : rappel de l'objectif de la Chronique et les actions
// disponibles pour le Veilleur selectionne (jour) ou pour resoudre la nuit.
internal class ActionBarPanel
{
    private readonly GameUIToolkit ui;

    private readonly VisualElement bottomBar;
    private readonly VisualElement objectiveBar;
    private readonly Label objectiveText;
    private readonly VisualElement actionBar;
    private readonly Label actionContext;
    private readonly VisualElement actionButtons;

    public ActionBarPanel(GameUIToolkit ui)
    {
        this.ui = ui;

        bottomBar     = ui.root.Q<VisualElement>("bottom-bar");
        objectiveBar  = ui.root.Q<VisualElement>("objective-bar");
        objectiveText = ui.root.Q<Label>("objective-text");
        actionBar     = ui.root.Q<VisualElement>("action-bar");
        actionContext = ui.root.Q<Label>("action-context");
        actionButtons = ui.root.Q<VisualElement>("action-buttons");
    }

    public void ApplyDimensions()
    {
        if (bottomBar == null) return;
        bottomBar.style.width = Length.Percent(ui.bottomBarWidthPercent);
        bottomBar.style.bottom = ui.panelMargin;
    }

    public void RefreshObjective()
    {
        string obj = ui.turns.eventEngine != null ? ui.turns.eventEngine.currentObjective : "";
        objectiveText.text = obj;
        ui.Show(objectiveBar, !string.IsNullOrEmpty(obj));
    }

    public void RefreshActions()
    {
        actionButtons.Clear();

        HeroState h = ui.selectedHeroId != null ? ui.state.GetHero(ui.selectedHeroId) : null;
        bool anyAction = false;

        if (ui.turns.phase == GamePhase.Day && h != null)
        {
            actionContext.text = h.currentRegionId.ToUpper().Replace("_", " ");

            foreach (var c in ui.turns.CreaturesAt(h.currentRegionId))
            {
                var btn = new Button(() => { ui.turns.AttackCreature(c.instanceId); ui.RefreshAll(); })
                { text = $"Affronter {c.displayName}" };
                btn.AddToClassList("btn");
                btn.AddToClassList("btn-danger");
                actionButtons.Add(btn);
                anyAction = true;
            }

            foreach (string item in ui.turns.ItemsAt(h.currentRegionId))
            {
                var btn = new Button(() => { ui.turns.PickUpItem(ui.selectedHeroId, item); ui.RefreshAll(); })
                { text = $"Ramasser {item}" };
                btn.AddToClassList("btn");
                btn.AddToClassList("btn-primary");
                actionButtons.Add(btn);
                anyAction = true;
            }

            var pass = new Button(() =>
            {
                ui.turns.PassHero(ui.selectedHeroId);
                ui.heroSheet.AdvanceIfSpent();
                ui.RefreshAll();
            })
            { text = "Passer le tour" };
            pass.AddToClassList("btn");
            actionButtons.Add(pass);
            anyAction = true;
        }
        else if (ui.turns.phase == GamePhase.Night)
        {
            actionContext.text = "LA NUIT TOMBE SUR THÉRA";

            var btn = new Button(() => { ui.turns.RunNight(); ui.RefreshAll(); })
            { text = "Résoudre la nuit" };
            btn.AddToClassList("btn");
            btn.AddToClassList("btn-warning");
            actionButtons.Add(btn);
            anyAction = true;
        }

        ui.Show(actionBar, anyAction);
    }
}
