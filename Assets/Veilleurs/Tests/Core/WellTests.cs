using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class WellTests
    {
        [Test]
        public void R13_1_and_R13_2_A_well_serves_one_hero_a_day()
        {
            Game game = World.Line("a", "b").Well("a").Start();

            game.Do(new DrinkWell(World.Player, World.Lame));

            Assert.That(game.Hero(World.Lame).Willpower, Is.EqualTo(10));
            Assert.That(game.Hero(World.Lame).Cycles, Is.EqualTo(6));
            game.AssertRefused(new DrinkWell(World.Player, World.Archere), Refusal.WellDried);
        }

        [Test]
        public void R13_2_The_well_fills_again_at_dawn()
        {
            Game game = World.Line("a").Well("a").Start();
            game.Do(new DrinkWell(World.Player, World.Lame));

            game.EndDays(World.AllHeroes);
            game.Do(new DrinkWell(World.Player, World.Lame));

            Assert.That(game.Hero(World.Lame).Willpower, Is.EqualTo(13));
        }

        [Test]
        public void R13_1_The_hero_must_stand_at_the_well()
        {
            World.Line("a", "b").Well("b").Start().AssertRefused(new DrinkWell(World.Player, World.Lame), Refusal.NoWellHere);
        }

        [Test]
        public void R13_3_A_hero_at_full_willpower_leaves_the_water_to_others()
        {
            Game game = World.Line("a", "b").Well("b").Fog("b", new HeroGainsWillpower(20)).Start();
            game.Move(World.Lame, "b");

            game.AssertRefused(new DrinkWell(World.Player, World.Lame), Refusal.WillpowerFull);
        }
    }
}
