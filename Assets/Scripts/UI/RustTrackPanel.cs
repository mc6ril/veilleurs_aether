using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// La piste de Rouille (colonne de droite) : construction des cases et
// rafraichissement de leur remplissage / etat critique / evenement.
internal class RustTrackPanel
{
    private readonly GameUIToolkit ui;

    private readonly VisualElement rustColumn;
    private readonly VisualElement rustTrack;
    private readonly Label rustValue;

    private readonly List<VisualElement> rustCells = new List<VisualElement>();

    public RustTrackPanel(GameUIToolkit ui)
    {
        this.ui = ui;

        rustColumn = ui.root.Q<VisualElement>("rust-column");
        rustTrack  = ui.root.Q<VisualElement>("rust-track");
        rustValue  = ui.root.Q<Label>("rust-value");
    }

    public void ApplyDimensions()
    {
        if (rustColumn == null) return;
        rustColumn.style.width = ui.rustColumnWidth;
        rustColumn.style.right = ui.panelMargin;
        rustColumn.style.top = ui.panelMargin;
        rustColumn.style.bottom = ui.panelMargin;
    }

    public void Build()
    {
        rustTrack.Clear();
        rustCells.Clear();

        for (int i = 1; i <= ui.state.rustLossThreshold; i++)
        {
            var cell = new VisualElement();
            cell.AddToClassList("rust-cell");

            var lbl = new Label(i.ToString());
            lbl.AddToClassList("rust-cell-label");
            cell.Add(lbl);

            rustTrack.Add(cell);
            rustCells.Add(cell);
        }
    }

    public void Refresh()
    {
        int cur = Mathf.Clamp(ui.state.rustLevel, 0, ui.state.rustLossThreshold);
        int max = ui.state.rustLossThreshold;

        for (int i = 0; i < rustCells.Count; i++)
        {
            int level = i + 1;
            var cell = rustCells[i];

            cell.RemoveFromClassList("rust-cell-filled");
            cell.RemoveFromClassList("rust-cell-critical");
            cell.RemoveFromClassList("rust-cell-final");
            cell.RemoveFromClassList("rust-cell-final-filled");
            cell.RemoveFromClassList("rust-cell-event");

            bool filled = level <= cur;
            bool isFinal = level == max;

            if (isFinal)
                cell.AddToClassList(filled ? "rust-cell-final-filled" : "rust-cell-final");
            else if (filled)
                cell.AddToClassList(level > max * 0.66f ? "rust-cell-critical" : "rust-cell-filled");

            if (ui.turns.eventEngine != null && ui.turns.eventEngine.HasRustEventAt(level))
                cell.AddToClassList("rust-cell-event");
        }

        rustValue.text = $"{cur}/{max}";
    }
}
