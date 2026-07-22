using UnityEngine.UIElements;

// Ecran d'ouverture : mise en place du lore, affichee une seule fois au
// lancement de la partie, avant que le joueur ne puisse agir. Se ferme
// via le bouton "Commencer". Meme gabarit que NarrativePanel (carte
// modale unique derriere l'overlay assombri).
internal class IntroPanel
{
    private readonly GameUIToolkit ui;
    private readonly VisualElement introCard;
    private readonly Label introTitleLabel;
    private readonly Label introTextLabel;
    private bool showing;

    internal bool IsShowing => showing;

    public IntroPanel(GameUIToolkit ui)
    {
        this.ui = ui;
        introCard = ui.root.Q<VisualElement>("intro-card");
        introTitleLabel = ui.root.Q<Label>("intro-title");
        introTextLabel = ui.root.Q<Label>("intro-text");

        ui.root.Q<Button>("intro-start").clicked += () =>
        {
            showing = false;
            ui.Show(introCard, false);
            ui.RefreshAll();
        };
    }

    // Affiche l'ecran d'ouverture si la Chronique en definit un. Sans
    // texte defini, ne s'affiche pas (retro-compatible avec une Chronique
    // qui n'aurait pas encore de openingNarrative).
    public void ShowIfNeeded()
    {
        var engine = ui.turns.eventEngine;
        string text = engine != null ? engine.openingNarrative : "";
        if (string.IsNullOrEmpty(text)) return;

        showing = true;
        introTitleLabel.text = engine.chronicleTitle;
        introTextLabel.text = text;
        ui.Show(ui.overlay, true);
        ui.Show(introCard, true);
    }
}
