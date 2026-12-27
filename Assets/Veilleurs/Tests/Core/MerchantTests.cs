using System.Collections.Generic;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class MerchantTests
    {
        private static readonly OfferDefinition Force = new OfferDefinition("force", 2, new Effect[] { new HeroGainsForce(1) });

        [TestCase(0, 3)]
        [TestCase(2, 1)]
        [TestCase(3, 0)]
        public void R12_1_and_R12_2_The_reward_is_split_between_willpower_and_the_common_purse(int willpower, int gold)
        {
            Game game = Won();

            game.Do(Share(willpower, gold));

            Assert.That(game.Hero(World.Lame).Willpower, Is.EqualTo(7 + willpower));
            Assert.That(game.Snapshot().Gold, Is.EqualTo(gold));
        }

        [TestCase(1, 1)]
        [TestCase(4, -1)]
        public void R12_2_The_split_must_match_the_reward(int willpower, int gold)
        {
            Won().AssertRefused(Share(willpower, gold), Refusal.InvalidShare);
        }

        [Test]
        public void R12_1_Without_a_merchant_there_is_no_gold()
        {
            Game game = World.Line("a").Creature("cible", World.Rampant, "a").Start(99, 1, 1, 99, 1, 1, 1, 1);
            game.EndDays(World.Archere, World.Tisseur);
            game.Attack(World.Lame);
            game.Join(World.Forgeron);

            game.AssertRefused(Share(2, 1), Refusal.InvalidShare);
        }

        [Test]
        public void R12_3_A_hero_buys_where_the_merchant_stands_without_spending_a_Cycle()
        {
            Game game = World.Line("a", "b").Merchant("b", Force).Fog("b", new GoldFound(3)).Start();
            game.Move(World.Lame, "b");

            ActionResult result = game.Do(new BuyOffer(World.Player, World.Lame, "force"));

            Assert.That(result.Facts, Is.EqualTo(new Fact[] { new OfferBought(World.Lame, "force"), new GoldChanged(-2, 1), new HeroForceChanged(World.Lame, 1, 3) }));
            Assert.That(game.Hero(World.Lame).Cycles, Is.EqualTo(5));
            game.AssertRefused(new BuyOffer(World.Player, World.Lame, "force"), Refusal.NotEnoughGold);
            game.AssertRefused(new BuyOffer(World.Player, World.Archere, "force"), Refusal.OfferNotHere);
        }

        private static Game Won()
        {
            Game game = World.Line("a").Merchant("a", Force).Creature("cible", World.Rampant, "a").Start(99, 1, 1, 1, 1);
            game.EndDays(World.Archere, World.Tisseur, World.Forgeron);
            game.Attack(World.Lame);
            return game;
        }

        private static ShareReward Share(int willpower, int gold)
        {
            return new ShareReward(World.Player, World.Lame, new Dictionary<string, int> { [World.Lame] = willpower }, gold);
        }
    }
}
