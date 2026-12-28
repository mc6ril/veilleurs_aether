namespace Veilleurs.Adapters
{
    public static class CommandIds
    {
        public const string Move = "aller";
        public const string UndoMove = "annuler-deplacement";
        public const string CancelMove = "annuler-trajet";
        public const string EndDay = "fin-journee";
        public const string JoinAll = "tous-participent";
        public const string ContinueAll = "tous-continuent";
        public const string KeepDice = "garder-des";
        public const string ConfirmShare = "valider-partage";
        public const string ResetShare = "refaire-partage";
        public const string SpreadWillpower = "tout-en-volonte";
        public const string SpreadGold = "tout-en-or";
        public const string Drink = "boire";
        public const string CloseBreach = "refermer-breche";
        public const string CloseStory = "fermer-recit";
        public const string CloseFight = "fermer-combat";

        public static string Attack(string creatureKey)
        {
            return "attaquer:" + creatureKey;
        }

        public static string Pick(string itemId)
        {
            return "ramasser:" + itemId;
        }

        public static string Buy(string offerId)
        {
            return "acheter:" + offerId;
        }

        public static string Drop(string itemId)
        {
            return "deposer:" + itemId;
        }

        public static string Give(string itemId, string heroId)
        {
            return "donner:" + itemId + ":" + heroId;
        }

        public static string Join(string heroId)
        {
            return "participer:" + heroId;
        }

        public static string Decline(string heroId)
        {
            return "refuser:" + heroId;
        }

        public static string Continue(string heroId)
        {
            return "continuer:" + heroId;
        }

        public static string Leave(string heroId)
        {
            return "retirer:" + heroId;
        }

        public static string Flip(string heroId, int dieIndex)
        {
            return "retourner:" + heroId + ":" + dieIndex;
        }

        public static string GivePoint(string heroId)
        {
            return "point:" + heroId;
        }

        public static string GiveCoin(string heroId)
        {
            return "piece:" + heroId;
        }

        public static string GiveGold(string heroId, int amount)
        {
            return "donner-or:" + heroId + ":" + amount;
        }
    }
}
