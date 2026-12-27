using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class FightEngagementTests
    {
        [Test]
        public void R5_1_A_melee_hero_attacks_only_in_its_region()
        {
            Game game = World.Line("a", "b").Creature("cible", World.Rampant, "b").Start();

            game.AssertRefused(new StartFight(World.Player, World.Lame, "cible"), Refusal.CreatureOutOfRange);
        }

        [Test]
        public void R5_1_A_ranged_hero_also_attacks_from_a_neighbouring_region()
        {
            Game game = World.Line("a", "b", "c").Creature("cible", World.Rampant, "b").Creature("loin", World.Rampant, "c").Start();

            game.AssertRefused(new StartFight(World.Player, World.Archere, "loin"), Refusal.CreatureOutOfRange);
            game.Attack(World.Archere);

            Assert.That(game.Snapshot().Fight.CreatureKey, Is.EqualTo("cible"));
        }

        [Test]
        public void R5_1_An_unknown_creature_is_refused()
        {
            Game game = World.Line("a", "b").Start();

            game.AssertRefused(new StartFight(World.Player, World.Lame, "fantome"), Refusal.UnknownCreature);
        }

        [Test]
        public void R5_2_Only_heroes_in_range_with_an_unfinished_day_are_invited()
        {
            Game game = World.Line("a", "b").Creature("cible", World.Rampant, "b").Start();
            game.Move(World.Lame, "b");
            game.EndDays(World.Tisseur);

            game.Attack(World.Lame);

            FightState fight = game.Snapshot().Fight;
            Assert.That(fight.Phase, Is.EqualTo(FightPhase.Gathering));
            Assert.That(fight.Awaited, Is.EqualTo(new[] { World.Archere }));
            Assert.That(fight.Participants, Is.EqualTo(new[] { World.Lame }));
        }

        [Test]
        public void R5_2_The_first_round_waits_for_every_answer()
        {
            Game game = World.Line("a", "b").Creature("cible", World.Rampant, "a").Start(1, 1, 1, 1, 1, 1, 1, 1);

            game.Attack(World.Lame);
            game.Decline(World.Archere);
            game.Decline(World.Tisseur);
            Assert.That(game.Snapshot().Fight.Round, Is.EqualTo(0));
            ActionResult result = game.Join(World.Forgeron);

            Assert.That(game.Snapshot().Fight.Round, Is.EqualTo(1));
            Assert.That(result.Facts.OfType<HeroRolled>().Select(roll => roll.HeroId), Is.EqualTo(new[] { World.Lame, World.Forgeron }));
        }

        [Test]
        public void R5_2_An_uninvited_hero_cannot_join()
        {
            Game game = World.Line("a", "b").Creature("cible", World.Rampant, "b").Start();
            game.Move(World.Lame, "b");
            game.Attack(World.Lame);

            game.AssertRefused(new JoinFight(World.Player, World.Forgeron), Refusal.NotAwaited);
        }

        [Test]
        public void R5_3_Nothing_else_happens_during_a_fight()
        {
            Game game = World.Line("a", "b").Creature("cible", World.Rampant, "a").Start();
            game.Attack(World.Lame);

            game.AssertRefused(new MoveHero(World.Player, World.Archere, "b"), Refusal.FightInProgress);
            game.AssertRefused(new EndDay(World.Player, World.Archere), Refusal.FightInProgress);
            game.AssertRefused(new StartFight(World.Player, World.Archere, "cible"), Refusal.FightInProgress);
        }

        [Test]
        public void Fight_answers_are_refused_outside_a_fight()
        {
            Game game = World.Line("a", "b").Start();

            game.AssertRefused(new ContinueFight(World.Player, World.Lame), Refusal.NotAwaited);
            game.AssertRefused(new KeepDice(World.Player, World.Tisseur), Refusal.NotAwaited);
        }
    }
}
