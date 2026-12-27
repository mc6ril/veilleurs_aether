using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class HeroAbilityTests
    {
        [Test]
        public void R2_4_Below_seven_willpower_a_hero_rolls_one_die_less()
        {
            Game game = World.Line("a", "b", "c", "d", "e", "f", "g").Creature("cible", World.Rampant, "g").Start(3, 4, 1, 1);
            game.Move(World.Lame, "g");

            ActionResult result = game.Attack(World.Lame);

            Assert.That(result.Single<HeroRolled>().Dice, Is.EqualTo(new[] { 3, 4 }));
        }

        [Test]
        public void R2_4_A_hero_always_rolls_at_least_one_die()
        {
            Game game = World.Line("a", "b", "c", "d", "e", "f", "g").Creature("cible", World.Rampant, "g").Start(4, 1, 1);
            game.Move(World.Tisseur, "g");
            game.Attack(World.Tisseur);

            Assert.That(game.Snapshot().Fight.Rolls.Single().Dice, Is.EqualTo(new[] { 4 }));
        }

        [Test]
        public void R2_5_La_Lame_absorbs_one_damage_per_lost_round()
        {
            Game game = Alone(World.Lame, 1, 1, 1, 5, 1);

            game.Attack(World.Lame);

            Assert.That(game.Hero(World.Lame).Willpower, Is.EqualTo(7 - (3 - 1)));
        }

        [Test]
        public void R2_6_Each_one_of_the_Archere_is_rerolled_once()
        {
            Game game = Alone(World.Archere, 1, 4, 1, 1, 6, 1, 1);

            ActionResult result = game.Attack(World.Archere);

            HeroRolled roll = result.Single<HeroRolled>();
            Assert.That(roll.FirstDice, Is.EqualTo(new[] { 1, 4, 1 }));
            Assert.That(roll.Dice, Is.EqualTo(new[] { 1, 4, 6 }));
        }

        [Test]
        public void R2_7_and_R2_11_The_Tisseur_flips_a_die_before_the_creature_rolls()
        {
            Game game = World.Line("a").Creature("cible", World.Rampant, "a").Start(1, 2, 3, 4, 1, 1);
            game.EndDays(World.Archere, World.Forgeron);
            game.Attack(World.Lame);
            ActionResult joined = game.Join(World.Tisseur);
            Assert.That(joined.Facts.OfType<CreatureRolled>(), Is.Empty);
            Assert.That(game.Snapshot().Fight.Phase, Is.EqualTo(FightPhase.Flipping));

            ActionResult result = game.Do(new FlipDie(World.Player, World.Tisseur, World.Lame, 0));

            Assert.That(result.Single<DieFlipped>().Value, Is.EqualTo(6));
            Assert.That(result.Single<RoundResolved>().HeroScore, Is.EqualTo(6 + 2 + 4 + 2));
        }

        [Test]
        public void R2_7_The_Tisseur_may_flip_its_own_die_or_none()
        {
            Game game = Alone(World.Tisseur, 2, 1, 1, 2, 1, 1);
            game.Attack(World.Tisseur);
            Assert.That(game.Do(new FlipDie(World.Player, World.Tisseur, World.Tisseur, 0)).Single<RoundResolved>().HeroScore, Is.EqualTo(7));

            game.Continue(World.Tisseur);

            Assert.That(game.Do(new KeepDice(World.Player, World.Tisseur)).Single<RoundResolved>().HeroScore, Is.EqualTo(4));
        }

        [Test]
        public void R2_7_Only_an_existing_die_of_the_fight_can_be_flipped()
        {
            Game game = Alone(World.Tisseur, 2);
            game.Attack(World.Tisseur);

            game.AssertRefused(new FlipDie(World.Player, World.Tisseur, World.Tisseur, 1), Refusal.UnknownDie);
            game.AssertRefused(new FlipDie(World.Player, World.Tisseur, World.Lame, 0), Refusal.UnknownDie);
        }

        [TestCase(1, 6)]
        [TestCase(2, 5)]
        [TestCase(3, 4)]
        public void R2_7_A_low_die_becomes_its_opposite(int rolled, int flipped)
        {
            Game game = Alone(World.Tisseur, rolled, 1, 1);
            game.Attack(World.Tisseur);

            ActionResult result = game.Do(new FlipDie(World.Player, World.Tisseur, World.Tisseur, 0));

            Assert.That(result.Single<DieFlipped>().Value, Is.EqualTo(flipped));
        }

        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void R2_7_A_die_is_never_flipped_to_a_lower_value(int rolled)
        {
            Game game = World.Line("a").Creature("cible", World.Rampant, "a").Start(rolled, 1, 1, 1);
            game.EndDays(World.Archere, World.Forgeron);
            game.Attack(World.Lame);
            game.Join(World.Tisseur);

            game.AssertRefused(new FlipDie(World.Player, World.Tisseur, World.Lame, 0), Refusal.DieTooHigh);
        }

        [Test]
        public void R2_11_The_Tisseur_is_not_awaited_when_no_die_can_be_flipped()
        {
            Game game = Alone(World.Tisseur, 4, 1, 1);

            ActionResult result = game.Attack(World.Tisseur);

            Assert.That(result.Single<RoundResolved>().HeroScore, Is.EqualTo(4 + 2));
            Assert.That(game.Snapshot().Fight.Phase, Is.EqualTo(FightPhase.Deciding));
        }

        [Test]
        public void R2_8_A_die_of_the_Forgeron_counts_at_least_three()
        {
            Game game = Alone(World.Forgeron, 1, 1, 2, 1, 1);

            ActionResult result = game.Attack(World.Forgeron);

            Assert.That(result.Single<RoundResolved>().HeroScore, Is.EqualTo(3 + 2));
        }

        [Test]
        public void R2_9_A_hero_at_zero_leaves_with_less_force_and_three_willpower()
        {
            Game game = World.Line("a").Creature("cible", World.Sentinelle, "a").Start(1, 1, 1, 8, 1);
            game.EndDays(World.Archere, World.Tisseur, World.Lame);

            ActionResult result = game.Attack(World.Forgeron);

            HeroState forgeron = game.Hero(World.Forgeron);
            Assert.That(result.Single<HeroFell>().HeroId, Is.EqualTo(World.Forgeron));
            Assert.That((forgeron.Willpower, forgeron.Force, forgeron.RegionId), Is.EqualTo((3, 1, "a")));
            Assert.That(game.Snapshot().Fight, Is.Null);
        }

        [Test]
        public void R2_9_Force_never_drops_below_one()
        {
            Game game = World.Line("a").Creature("cible", World.Sentinelle, "a").Start(1, 1, 1, 8, 1, 1, 1, 8, 1);
            game.EndDays(World.Archere, World.Tisseur, World.Lame);
            game.Attack(World.Forgeron);

            game.Attack(World.Forgeron);

            Assert.That(game.Hero(World.Forgeron).Force, Is.EqualTo(1));
        }

        private static Game Alone(string heroId, params int[] dice)
        {
            Game game = World.Line("a").Creature("cible", World.Rampant, "a").Start(dice);
            game.EndDays(World.AllHeroes.Where(id => id != heroId).ToArray());
            return game;
        }
    }
}
