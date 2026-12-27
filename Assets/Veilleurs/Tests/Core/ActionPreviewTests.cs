using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class ActionPreviewTests
    {
        [Test]
        public void A_preview_gives_the_answer_without_playing()
        {
            GameDefinition definition = World.Line("a", "b").Creature("cible", World.Rampant, "b").Definition();
            GameState state = Game.Create(definition, new[] { World.Player }, new SeededDice(1)).PublicSnapshot();
            ActionPreview preview = new ActionPreview(definition);

            Assert.That(preview.IsAllowed(state, new StartFight(World.Player, World.Archere, "cible")), Is.True);
            Assert.That(preview.IsAllowed(state, new StartFight(World.Player, World.Lame, "cible")), Is.False);
            Assert.That(state.Fight, Is.Null);
        }
    }
}
