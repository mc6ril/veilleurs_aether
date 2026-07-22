using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

// Les modales de combat : proposition de participation, resolution du
// combat, puis fin de partie. Une seule s'affiche a la fois, selon la
// priorite geree ici (narratif > participation > combat > fin).
internal class CombatModals
{
    private readonly GameUIToolkit ui;

    private readonly VisualElement participationModal;
    private readonly Label participationTextLabel;
    private readonly VisualElement combatModal;
    private readonly Label combatTitle;
    private readonly Label enemyName;
    private readonly VisualElement enemyHpFill;
    private readonly Label enemyHpText;
    private readonly VisualElement combatHeroesList;
    private readonly ScrollView combatLog;
    private readonly VisualElement gameoverModal;
    private readonly Label gameoverTitle;
    private readonly Label gameoverText;
    private readonly Label gameoverStats;

    public CombatModals(GameUIToolkit ui)
    {
        this.ui = ui;

        participationModal     = ui.root.Q<VisualElement>("participation-modal");
        participationTextLabel = ui.root.Q<Label>("participation-text");
        combatModal      = ui.root.Q<VisualElement>("combat-modal");
        combatTitle      = ui.root.Q<Label>("combat-title");
        enemyName        = ui.root.Q<Label>("enemy-name");
        enemyHpFill      = ui.root.Q<VisualElement>("enemy-hp");
        enemyHpText      = ui.root.Q<Label>("enemy-hp-text");
        combatHeroesList = ui.root.Q<VisualElement>("combat-heroes");
        combatLog        = ui.root.Q<ScrollView>("combat-log");
        gameoverModal    = ui.root.Q<VisualElement>("gameover-modal");
        gameoverTitle    = ui.root.Q<Label>("gameover-title");
        gameoverText     = ui.root.Q<Label>("gameover-text");
        gameoverStats    = ui.root.Q<Label>("gameover-stats");

        ui.root.Q<Button>("btn-join").clicked += () =>
        {
            string next = ui.turns.pendingParticipants.FirstOrDefault();
            if (next != null) ui.turns.SetParticipation(next, true);
            ui.heroSheet.AdvanceIfSpent();
            ui.RefreshAll();
        };

        ui.root.Q<Button>("btn-decline").clicked += () =>
        {
            string next = ui.turns.pendingParticipants.FirstOrDefault();
            if (next != null) ui.turns.SetParticipation(next, false);
            ui.heroSheet.AdvanceIfSpent();
            ui.RefreshAll();
        };

        // Fin de partie : on recharge la scene entiere pour repartir d'un
        // etat totalement propre (aucun etat de partie ne survit).
        ui.root.Q<Button>("btn-restart").clicked += () =>
        {
            MainMenuController.openSetupOnLoad = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        };

        ui.root.Q<Button>("btn-quit").clicked += () =>
        {
            MainMenuController.openSetupOnLoad = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        };
    }

    public void RefreshModals()
    {
        // Priorite : narratif > participation > combat > fin
        if (ui.narrative.HasPending && !ui.narrative.IsShowing)
        {
            ui.narrative.ShowNextNarrativeOrRefresh();
            return;
        }

        if (ui.narrative.IsShowing) return;

        bool participation = ui.turns.phase == GamePhase.AwaitingCombatParticipants;
        bool combat = ui.turns.phase == GamePhase.Combat && ui.turns.activeCombat != null;
        bool over = ui.turns.phase == GamePhase.GameOver;

        ui.Show(participationModal, participation);
        ui.Show(combatModal, combat);
        ui.Show(gameoverModal, over);
        ui.narrative.Hide();
        ui.Show(ui.overlay, participation || combat || over);

        if (participation) FillParticipation();
        if (combat) FillCombat();
        if (over) FillGameOver();
    }

    internal void HideAll()
    {
        ui.Show(participationModal, false);
        ui.Show(combatModal, false);
        ui.Show(gameoverModal, false);
    }

    private void FillParticipation()
    {
        string next = ui.turns.pendingParticipants.FirstOrDefault();
        string enemy = ui.turns.combatTarget != null ? ui.turns.combatTarget.displayName : "?";
        participationTextLabel.text = next != null
            ? $"{enemy} se dresse devant vous.\n\n{next} rejoint-il le combat ?"
            : "";
    }

    private void FillCombat()
    {
        var c = ui.turns.activeCombat;
        if (c == null) return;

        combatTitle.text = "AFFRONTEMENT";
        enemyName.text = c.enemy.name;

        float pct = c.enemy.maxWillpower > 0
            ? Mathf.Clamp01((float)c.enemy.willpower / c.enemy.maxWillpower) * 100f
            : 0f;
        enemyHpFill.style.width = Length.Percent(pct);
        enemyHpText.text = $"{Mathf.Max(0, c.enemy.willpower)} / {c.enemy.maxWillpower}";

        combatHeroesList.Clear();
        foreach (var ch in c.heroes)
        {
            var row = new VisualElement();
            row.AddToClassList("combat-hero-row");
            if (ch.retired || ch.IsDown) row.AddToClassList("combat-hero-retired");

            var n = new Label(ch.name);
            n.AddToClassList("combat-hero-name");
            row.Add(n);

            string st = ch.IsDown ? "à terre" : ch.retired ? "retiré" : $"♥{ch.willpower} · {ch.cyclesRemaining}◈";
            var s = new Label(st);
            s.AddToClassList("combat-hero-state");
            row.Add(s);

            combatHeroesList.Add(row);
        }

        // Journal complet du combat (jets de des detailles par combattant,
        // resultat de chaque round) : cf. Combatcontroller.RollRound pour
        // le format des lignes.
        combatLog.Clear();
        foreach (string line in c.log)
        {
            var lbl = new Label(line);
            lbl.AddToClassList("combat-log-line");

            if (line.StartsWith("---")) lbl.AddToClassList("combat-log-round");
            else if (line.StartsWith("  ")) lbl.AddToClassList("combat-log-detail");
            else if (line.Contains(" contre ")) lbl.AddToClassList("combat-log-outcome");

            combatLog.Add(lbl);
        }

        // Defile jusqu'au dernier evenement (layout pas encore resolu dans
        // la meme frame que l'ajout des lignes, d'ou le schedule).
        combatLog.schedule.Execute(() => combatLog.scrollOffset = new Vector2(0, float.MaxValue));
    }

    private void FillGameOver()
    {
        bool win = ui.turns.endReason == GameEndReason.Victory;

        gameoverTitle.text = win ? "CHRONIQUE ACCOMPLIE" : "LA ROUILLE L'EMPORTE";
        gameoverTitle.EnableInClassList("gameover-title-defeat", !win);

        string victoryText = ui.turns.eventEngine != null && !string.IsNullOrEmpty(ui.turns.eventEngine.victoryNarrative)
            ? ui.turns.eventEngine.victoryNarrative
            : "La Relique rejoint le Cœur. Théra respire encore — pour cette fois.";

        gameoverText.text = win
            ? victoryText
            : ui.turns.endReason == GameEndReason.RustMax
                ? "La Rouille a fini par recouvrir chaque pierre du Cœur-Citadelle. Théra s'éteint, lentement, sans un bruit."
                : "Les derniers Veilleurs sont tombés, et plus personne ne veille sur Théra.";

        gameoverStats.text = $"JOUR {ui.turns.day}  ·  ROUILLE {ui.state.rustLevel}/{ui.state.rustLossThreshold}";
    }
}
