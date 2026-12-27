using System;
using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class PlayersTests
    {
        [TestCase(1, new[] { 4 })]
        [TestCase(2, new[] { 2, 2 })]
        [TestCase(3, new[] { 2, 1, 1 })]
        [TestCase(4, new[] { 1, 1, 1, 1 })]
        public void R1_3_The_four_heroes_are_shared_between_players(int playerCount, int[] expected)
        {
            Game game = Create(playerCount);

            Assert.That(game.Snapshot().Players.Select(player => player.HeroIds.Count), Is.EqualTo(expected));
            Assert.That(game.Snapshot().Players.SelectMany(player => player.HeroIds), Is.EquivalentTo(World.AllHeroes));
        }

        [TestCase(0)]
        [TestCase(5)]
        public void R1_2_A_game_needs_one_to_four_players(int playerCount)
        {
            Assert.That(() => Create(playerCount), Throws.InstanceOf<ArgumentException>());
        }

        [Test]
        public void R1_4_A_player_cannot_decide_for_the_hero_of_another_player()
        {
            Game game = Create(2);
            string otherHero = game.Snapshot().Players[1].HeroIds[0];

            game.AssertRefused(new MoveHero("joueur-1", otherHero, "b"), Refusal.NotYourHero);
        }

        [Test]
        public void R2_2_Heroes_start_with_seven_willpower_and_two_force()
        {
            Game game = Create(1);

            Assert.That(game.Snapshot().Heroes.Select(hero => (hero.Willpower, hero.Force)), Is.All.EqualTo((7, 2)));
        }

        private static Game Create(int playerCount)
        {
            string[] players = Enumerable.Range(1, playerCount).Select(number => "joueur-" + number).ToArray();
            return Game.Create(World.Line("a", "b").Definition(), players, new ScriptedDice());
        }
    }
}
