using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// La file des moments narratifs scenarises : ils s'affichent en carte
// modale, un a la fois, avant de laisser la main aux autres modales
// (participation, combat, fin de partie).
internal class NarrativePanel
{
    private readonly GameUIToolkit ui;

    private readonly VisualElement narrativeCard;
    private readonly Label narrativeTextLabel;

    private readonly Queue<string> narrativeQueue = new Queue<string>();
    private bool showingNarrative;

    internal bool HasPending => narrativeQueue.Count > 0;
    internal bool IsShowing => showingNarrative;

    public NarrativePanel(GameUIToolkit ui)
    {
        this.ui = ui;

        narrativeCard      = ui.root.Q<VisualElement>("narrative-card");
        narrativeTextLabel = ui.root.Q<Label>("narrative-text");

        ui.root.Q<Button>("narrative-continue").clicked += () =>
        {
            showingNarrative = false;
            ShowNextNarrativeOrRefresh();
        };
    }

    // Les messages du moteur partent en Console ; les textes narratifs
    // sont extraits pour etre presentes en cartes.
    public void DrainTurnLog()
    {
        foreach (string line in ui.turns.log)
            Debug.Log($"[Veilleurs] {line}");
        ui.turns.log.Clear();

        var engine = ui.turns.eventEngine;
        if (engine != null && engine.pendingNarratives.Count > 0)
        {
            foreach (string n in engine.pendingNarratives)
                narrativeQueue.Enqueue(n);
            engine.pendingNarratives.Clear();
        }
    }

    public void ShowNextNarrativeOrRefresh()
    {
        if (narrativeQueue.Count > 0)
        {
            showingNarrative = true;
            narrativeTextLabel.text = narrativeQueue.Dequeue();

            ui.Show(ui.overlay, true);
            ui.Show(narrativeCard, true);
            ui.modals.HideAll();
        }
        else
        {
            showingNarrative = false;
            ui.modals.RefreshModals();
        }
    }

    internal void Hide() => ui.Show(narrativeCard, false);
}
