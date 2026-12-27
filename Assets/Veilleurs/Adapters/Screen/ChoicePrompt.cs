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

        public string For(GameState state)
        {
            if (state.Status != GameStatus.InProgress)
            {
                return string.Empty;
            }

            if (state.Reward != null)
            {
                return _usesGold
                    ? $"Partagez la récompense, {state.Reward.Amount} points : en volonté pour les vainqueurs, ou en or pour la bourse commune."
                    : $"Partagez {state.Reward.Amount} de volonté entre les vainqueurs.";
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
