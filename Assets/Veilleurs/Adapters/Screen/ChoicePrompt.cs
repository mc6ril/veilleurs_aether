using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    internal sealed class ChoicePrompt
    {
        public string For(GameState state)
        {
            if (state.Status != GameStatus.InProgress)
            {
                return string.Empty;
            }

            if (state.Reward != null)
            {
                return $"Partagez {state.Reward.Amount} de volonté entre les vainqueurs, puis validez.";
            }

            switch (state.Fight?.Phase)
            {
                case FightPhase.Gathering:
                    return "Qui participe ? Chaque héros à portée doit répondre.";
                case FightPhase.Flipping:
                    return "Le Tisseur peut retourner un petit dé : touchez-le, ou gardez les dés.";
                case FightPhase.Deciding:
                    return "Continuer coûte 1 Cycle par héros. Si tous se retirent, la créature récupère toute sa volonté.";
                default:
                    return string.Empty;
            }
        }
    }
}
