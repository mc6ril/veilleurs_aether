using System.Linq;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    internal sealed class ChoicePrompt
    {
        private readonly GameNames _names;

        public ChoicePrompt(GameNames names)
        {
            _names = names;
        }

        public string For(GameState state)
        {
            if (state.Status != GameStatus.InProgress)
            {
                return string.Empty;
            }

            if (state.Reward != null)
            {
                string winners = string.Join(" et ", state.Reward.HeroIds.Select(_names.Hero));
                return $"Partagez {state.Reward.Amount} de volonté entre {winners}, puis validez. La partie reprend ensuite.";
            }

            switch (state.Fight?.Phase)
            {
                case FightPhase.Gathering:
                    return "Combat : qui participe ? Chaque héros à portée doit répondre.";
                case FightPhase.Flipping:
                    return "Le Tisseur peut retourner un dé avant le jet de la créature.";
                case FightPhase.Deciding:
                    return "Combat : continuer ou se retirer ? Chaque participant doit répondre.";
                default:
                    return string.Empty;
            }
        }
    }
}
