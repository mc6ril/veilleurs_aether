namespace Veilleurs.Core
{
    public sealed class ActionPreview
    {
        private readonly GameDefinition _definition;

        public ActionPreview(GameDefinition definition)
        {
            _definition = definition;
        }

        public bool IsAllowed(GameState state, GameAction action)
        {
            return Game.Restore(_definition, state, new SeededDice(0)).Execute(action).Refusal == Refusal.None;
        }
    }
}
