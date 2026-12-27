using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class FightRoundTests
    {
        [Test]
        public void R5_4_Each_round_costs_a_cycle()
        {
            Game game = Duel(World.Lame, 6, 1, 1, 1, 1);

            game.Attack(World.Lame);

            Assert.That(game.Hero(World.Lame).Cycles, Is.EqualTo(5));
        }

        [Test]
        public void R5_4_A_round_uses_extra_cycles_when_needed()
        {
            Game game = World.Line("a", "b", "c", "d", "e", "f", "g").Creature("cible", World.Rampant, "g").Start(1, 1, 2, 1);
            game.Move(World.Lame, "g");

            game.Attack(World.Lame);

            Assert.That(game.Hero(World.Lame).OvertimeUsed, Is.EqualTo(1));
            Assert.That(game.Hero(World.Lame).Willpower, Is.EqualTo(5));
        }

        [Test]
        public void R5_4_A_hero_who_cannot_pay_leaves_the_fight()
        {
            Game game = World.Line("a", "b", "c", "d", "e", "f", "g", "h", "i").Creature("cible", World.Rampant, "i").Start(1, 1, 2, 1);
            game.Move(World.Lame, "g");
            game.Move(World.Lame, "h");
            game.Move(World.Lame, "i");

            ActionResult result = game.Attack(World.Lame);

            Assert.That(game.Hero(World.Lame).Willpower, Is.EqualTo(1));
            Assert.That(result.Single<FightEnded>().CreatureKey, Is.EqualTo("cible"));
            Assert.That(game.Snapshot().Fight, Is.Null);
        }

        [Test]
        public void R5_5_to_R5_7_The_losing_side_takes_the_difference()
        {
            Game game = Duel(World.Lame, 5, 2, 1, 3, 2);

            ActionResult result = game.Attack(World.Lame);

            RoundResolved round = result.Single<RoundResolved>();
            Assert.That((round.HeroScore, round.CreatureScore), Is.EqualTo((7, 4)));
            Assert.That(game.Snapshot().Creatures.Single().Willpower, Is.EqualTo(7));
            Assert.That(game.Hero(World.Lame).Willpower, Is.EqualTo(7));
        }

        [Test]
        public void R5_5_The_group_score_adds_every_best_die_and_force()
        {
            Game game = World.Line("a").Creature("cible", World.Rampant, "a").Start(5, 1, 1, 4, 2, 2, 6, 6);
            game.EndDays(World.Archere, World.Tisseur);

            game.Attack(World.Lame);
            ActionResult result = game.Join(World.Forgeron);

            Assert.That(result.Single<RoundResolved>().HeroScore, Is.EqualTo(5 + 2 + 4 + 2));
        }

        [Test]
        public void R5_8_A_tie_hurts_nobody()
        {
            Game game = Duel(World.Forgeron, 5, 1, 1, 6, 1);

            game.Attack(World.Forgeron);

            Assert.That(game.Snapshot().Creatures.Single().Willpower, Is.EqualTo(10));
            Assert.That(game.Hero(World.Forgeron).Willpower, Is.EqualTo(7));
        }

        [Test]
        public void R5_9_Melee_heroes_take_the_damage_first()
        {
            Game game = World.Line("a").Creature("cible", World.Sentinelle, "a").Start(4, 3, 3, 2, 2, 2, 8, 1);
            game.EndDays(World.Lame, World.Tisseur);

            game.Attack(World.Archere);
            game.Join(World.Forgeron);

            Assert.That(game.Hero(World.Archere).Willpower, Is.EqualTo(7));
            Assert.That(game.Hero(World.Forgeron).Willpower, Is.EqualTo(5));
        }

        [Test]
        public void R5_9_Without_melee_ranged_heroes_take_it()
        {
            Game game = Duel(World.Archere, 2, 2, 2, 5, 1);

            game.Attack(World.Archere);

            Assert.That(game.Hero(World.Archere).Willpower, Is.EqualTo(5));
        }

        [Test]
        public void R5_10_Damage_is_split_and_the_rest_goes_to_the_highest_willpower()
        {
            Game game = World.Line("a", "b", "c", "d", "e", "f", "g", "h").Creature("cible", World.Sentinelle, "h")
                .Start(4, 2, 2, 8, 1);
            game.Move(World.Archere, "g");
            game.Move(World.Archere, "h");
            game.Move(World.Tisseur, "g");

            game.Attack(World.Archere);
            game.Join(World.Tisseur);
            Assert.That((game.Hero(World.Archere).Willpower, game.Hero(World.Tisseur).Willpower), Is.EqualTo((3, 5)));
            game.Do(new KeepDice(World.Player, World.Tisseur));

            Assert.That((game.Hero(World.Archere).Willpower, game.Hero(World.Tisseur).Willpower), Is.EqualTo((2, 3)));
        }

        [Test]
        public void R5_11_The_round_is_followed_by_a_choice()
        {
            Game game = Duel(World.Lame, 1, 1, 1, 2, 1, 1, 1, 1, 2, 1);

            game.Attack(World.Lame);
            Assert.That(game.Snapshot().Fight.Phase, Is.EqualTo(FightPhase.Deciding));
            game.Continue(World.Lame);

            Assert.That(game.Snapshot().Fight.Round, Is.EqualTo(2));
        }

        [Test]
        public void R5_11_The_others_go_on_after_a_retreat()
        {
            Game game = World.Line("a").Creature("cible", World.Rampant, "a").Start(1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1);
            game.EndDays(World.Archere, World.Tisseur);
            game.Attack(World.Lame);
            game.Join(World.Forgeron);

            game.Leave(World.Lame);
            game.Continue(World.Forgeron);

            Assert.That(game.Snapshot().Fight.Participants, Is.EqualTo(new[] { World.Forgeron }));
            game.AssertRefused(new JoinFight(World.Player, World.Lame), Refusal.NotAwaited);
        }

        [Test]
        public void R5_12_The_creature_recovers_when_nobody_is_left()
        {
            Game game = Duel(World.Lame, 6, 1, 1, 1, 1);
            game.Attack(World.Lame);
            Assert.That(game.Snapshot().Creatures.Single().Willpower, Is.EqualTo(4));

            game.Leave(World.Lame);

            Assert.That(game.Snapshot().Fight, Is.Null);
            Assert.That(game.Snapshot().Creatures.Single().Willpower, Is.EqualTo(10));
        }

        private static Game Duel(string heroId, params int[] dice)
        {
            Game game = World.Line("a").Creature("cible", World.Rampant, "a").Start(dice);
            game.EndDays(World.AllHeroes.Where(id => id != heroId).ToArray());
            return game;
        }
    }
}
