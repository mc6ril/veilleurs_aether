using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    internal sealed class ChoicePrompt
    {
        private readonly bool _usesGold;

        public ChoicePrompt(bool usesGold)
        {
            _usesGold = usesGold;
        }

        public string For(GameState state, int given)
        {
            if (state.Status != GameStatus.InProgress)
            {
                return string.Empty;
            }

            if (state.Reward != null)
            {
                int left = state.Reward.Amount - given;
                string choice = _usesGold ? "Chaque point devient 1 de volonté ou 1 or pour un vainqueur." : "Chaque point rend 1 de volonté à un vainqueur.";
                return left == 0
                    ? "Tout est partagé. Validez pour encaisser."
                    : $"Récompense : il reste {FrenchText.Count(left, "point")} à donner. {choice}";
            }

            switch (state.Fight?.Phase)
            {
                case FightPhase.Gathering:
                    return "Qui se bat ? Chaque héros à portée choisit.";
                case FightPhase.Flipping:
                    return "Le Tisseur peut retourner un dé entouré d'or : touchez-le, ou gardez les dés.";
                case FightPhase.Deciding:
                    return "Un round de plus coûte 1 Cycle à chaque héros. Si tous se retirent, la créature récupère toute sa volonté.";
                default:
                    return string.Empty;
            }
        }
    }
}
