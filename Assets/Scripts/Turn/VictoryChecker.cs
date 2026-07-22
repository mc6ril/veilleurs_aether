using System.Linq;

// Condition de victoire de la Chronique : l'objet de victoire doit se
// trouver, porte par un heros vivant, dans la region cible.
internal class VictoryChecker
{
    private readonly TurnController tc;

    public VictoryChecker(TurnController tc)
    {
        this.tc = tc;
    }

    public void CheckVictory()
    {
        if (tc.phase == GamePhase.GameOver) return;
        if (string.IsNullOrEmpty(tc.victoryItemId) || string.IsNullOrEmpty(tc.victoryRegionId)) return;

        bool delivered = tc.state.heroes.Any(h =>
            !h.IsDown
            && h.currentRegionId == tc.victoryRegionId
            && h.inventory.Contains(tc.victoryItemId));

        if (delivered)
        {
            tc.phase = GamePhase.GameOver;
            tc.endReason = GameEndReason.Victory;
            tc.log.Add("*** VICTOIRE : la Chronique est accomplie ! ***");
        }
    }
}
