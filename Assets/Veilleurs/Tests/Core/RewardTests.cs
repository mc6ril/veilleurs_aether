using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class RewardTests
    {
        [Test]
        public void R5_13_and_R5_14_A_lone_winner_takes_the_whole_reward()
        {
            Game game = World.Line("a").Creature("cible", World.Rampant, "a").Start(6, 1, 1, 1, 1, 6, 1, 1, 1, 1);
            game.EndDays(World.Archere, World.Tisseur, World.Forgeron);
            game.Attack(World.Lame);

            ActionResult result = game.Continue(World.Lame);

            Assert.That(result.Single<CreatureDefeated>().CreatureKey, Is.EqualTo("cible"));
            Assert.That(game.Snapshot().Creatures, Is.Empty);
            Assert.That(game.Snapshot().Fight, Is.Null);
            Assert.That(game.Hero(World.Lame).Willpower, Is.EqualTo(10));
        }

        [Test]
        public void R5_14_The_last_fighters_share_the_reward_freely()
        {
            Game game = Won();

            game.AssertRefused(new MoveHero(World.Player, World.Archere, "b"), Refusal.RewardPending);
            game.Do(Share(1, 2));

            Assert.That(game.Hero(World.Lame).Willpower, Is.EqualTo(8));
            Assert.That(game.Hero(World.Forgeron).Willpower, Is.EqualTo(9));
            Assert.That(game.Snapshot().Reward, Is.Null);
        }

        [Test]
        public void R5_14_The_shares_must_match_the_reward_and_its_winners()
        {
            Game game = Won();

            game.AssertRefused(Share(1, 1), Refusal.InvalidShare);
            game.AssertRefused(Share(4, -1), Refusal.InvalidShare);
            game.AssertRefused(
                new ShareReward(World.Player, World.Lame, new Dictionary<string, int> { [World.Archere] = 3 }, new Dictionary<string, int>()),
                Refusal.InvalidShare);
            game.AssertRefused(
                new ShareReward(World.Player, World.Archere, new Dictionary<string, int> { [World.Lame] = 3 }, new Dictionary<string, int>()),
                Refusal.NotAwaited);
        }

        [Test]
        public void R2_3_Willpower_never_exceeds_twenty()
        {
            Game game = World.Line("a").Creature("1", World.Rampant, "a").Creature("2", World.Rampant, "a")
                .Creature("3", World.Rampant, "a").Creature("4", World.Rampant, "a").Creature("5", World.Rampant, "a")
                .Start(Enumerable.Repeat(new[] { 99, 1, 1, 1, 1 }, 5).SelectMany(roll => roll).ToArray());
            game.EndDays(World.Archere, World.Tisseur, World.Forgeron);

            foreach (string key in new[] { "1", "2", "3", "4", "5" })
            {
                game.Attack(World.Lame, key);
            }

            Assert.That(game.Hero(World.Lame).Willpower, Is.EqualTo(20));
        }

        private static Game Won()
        {
            Game game = World.Line("a", "b").Creature("cible", World.Rampant, "a").Start(6, 1, 1, 6, 1, 1, 1, 1);
            game.Move(World.Archere, "b");
            game.EndDays(World.Tisseur);
            game.Attack(World.Lame);
            game.Decline(World.Archere);
            game.Join(World.Forgeron);
            return game;
        }

        private static ShareReward Share(int lame, int forgeron)
        {
            return new ShareReward(World.Player, World.Lame, new Dictionary<string, int> { [World.Lame] = lame, [World.Forgeron] = forgeron }, new Dictionary<string, int>());
        }
    }
}
