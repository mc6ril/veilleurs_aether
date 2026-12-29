using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class UndoMoveTests
    {
        [Test]
        public void R4_7_Undoing_a_move_gives_back_the_region_the_cycles_and_the_willpower()
        {
            Game game = World.Line("a", "b", "c", "d", "e", "f", "g", "h").Start();
            game.Move(World.Lame, "g");
            game.Move(World.Lame, "h");

            ActionResult result = game.Do(Undo(World.Lame));

            HeroState lame = game.Hero(World.Lame);
            Assert.That((lame.RegionId, lame.Cycles, lame.OvertimeUsed, lame.Willpower), Is.EqualTo(("g", 0, 0, 7)));
            Assert.That(result.Single<MoveUndone>().RegionId, Is.EqualTo("g"));
        }

        [Test]
        public void R4_7_Moves_are_undone_one_by_one_from_the_last()
        {
            Game game = World.Line("a", "b", "c").Start();
            game.Move(World.Lame, "b");
            game.Move(World.Archere, "c");

            game.AssertRefused(Undo(World.Lame), Refusal.NothingToUndo);
            game.Do(Undo(World.Archere));
            game.Do(Undo(World.Lame));

            Assert.That((game.Hero(World.Lame).RegionId, game.Hero(World.Archere).RegionId), Is.EqualTo(("a", "a")));
            game.AssertRefused(Undo(World.Lame), Refusal.NothingToUndo);
        }

        [Test]
        public void R4_7_Another_action_makes_earlier_moves_final()
        {
            Game game = World.Line("a", "b").Start();
            game.Move(World.Lame, "b");
            game.EndDays(World.Archere);

            game.AssertRefused(Undo(World.Lame), Refusal.NothingToUndo);
        }

        [Test]
        public void R4_7_A_move_that_reveals_a_fog_is_final()
        {
            Game game = World.Line("a", "b").Fog("b").Start();
            game.Move(World.Lame, "b");

            game.AssertRefused(Undo(World.Lame), Refusal.NothingToUndo);
        }

        [Test]
        public void R4_7_A_restored_game_can_still_undo()
        {
            GameDefinition definition = World.Line("a", "b").Definition();
            Game game = Game.Create(definition, new[] { World.Player }, new SeededDice(1));
            game.Move(World.Lame, "b");

            Game restored = Game.Restore(definition, game.Snapshot(), new SeededDice(1));
            restored.Do(Undo(World.Lame));

            Assert.That(restored.Hero(World.Lame).RegionId, Is.EqualTo("a"));
        }

        [Test]
        public void R4_8_An_undone_move_forgets_the_lanterns_it_lit()
        {
            Game game = World.Line("a", "b", "c").Start();
            game.Move(World.Lame, "b");
            game.Move(World.Lame, "c");

            game.Do(Undo(World.Lame));

            Assert.That(game.Hero(World.Lame).VisitedRegions, Is.EqualTo(new[] { "b" }));
        }

        private static UndoMove Undo(string heroId)
        {
            return new UndoMove(World.Player, heroId);
        }
    }
}
