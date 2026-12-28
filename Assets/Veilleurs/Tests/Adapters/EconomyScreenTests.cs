using System.Linq;
using NUnit.Framework;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class EconomyScreenTests
    {
        private readonly GameData _data = WithMerchantAndWell(new GameDataReader(ProjectFiles.DataFolder).Read("tutoriel"));

        [Test]
        public void R12_2_The_share_starts_empty_and_the_rest_can_be_given_at_once()
        {
            GameState state = Started();
            state.Reward = new RewardState { Amount = 5, HeroIds = { "lame", "forgeron" } };
            IGameScreen screen = Resume(state);
            ScreenPlayer player = new ScreenPlayer(screen);
            Assert.That(screen.View.Commands.Single(command => command.Id == CommandIds.ConfirmShare).IsEnabled, Is.False);
            Assert.That(screen.View.Prompt, Does.Contain("5 points"));

            player.Press(CommandIds.GivePoint("lame"));
            player.Press(CommandIds.SpreadGold);
            player.Press(CommandIds.ConfirmShare);

            Assert.That(screen.View.Heroes.Select(hero => (hero.Id, hero.Willpower, hero.Gold)), Is.SupersetOf(new[] { ("lame", 8, 2), ("forgeron", 7, 2) }));
        }

        [Test]
        public void R12_5_Gold_is_offered_to_the_heroes_of_the_same_region()
        {
            GameState state = Started();
            state.Heroes.Single(hero => hero.Id == "lame").Gold = 3;
            IGameScreen screen = Resume(state);
            screen.SelectHero("lame");

            screen.Press(CommandIds.GiveGold("forgeron", 3));

            Assert.That(screen.View.Heroes.Single(hero => hero.Id == "forgeron").Gold, Is.EqualTo(3));
        }

        [Test]
        public void R12_2_The_reward_can_become_gold_even_for_a_lone_winner()
        {
            GameState state = Started();
            state.Reward = new RewardState { Amount = 3, HeroIds = { "lame" } };
            IGameScreen screen = Resume(state);
            ScreenPlayer player = new ScreenPlayer(screen);

            player.Press(CommandIds.GiveCoin("lame"));
            player.Press(CommandIds.GiveCoin("lame"));
            player.Press(CommandIds.GivePoint("lame"));
            player.Press(CommandIds.ConfirmShare);

            Assert.That(screen.View.Heroes.Single(hero => hero.Id == "lame").Gold, Is.EqualTo(2));
            Assert.That(screen.View.Heroes.Single(hero => hero.Id == "lame").Willpower, Is.EqualTo(8));
        }

        [TestCase(1, false)]
        [TestCase(2, true)]
        public void R12_3_The_offers_are_shown_to_a_hero_at_the_merchant(int gold, bool isEnabled)
        {
            GameState state = Started();
            state.Heroes.Single(hero => hero.Id == "lame").Gold = gold;

            IGameScreen screen = Resume(state);

            Assert.That(screen.View.Commands.Single(command => command.Id == CommandIds.Buy("force")).IsEnabled, Is.EqualTo(isEnabled));
        }

        [Test]
        public void R13_2_A_well_is_offered_until_a_hero_drinks()
        {
            IGameScreen screen = Resume(Started());
            Assert.That(Well(screen).CommandId, Is.EqualTo(CommandIds.Drink));

            screen.Press(CommandIds.Drink);

            Assert.That((Well(screen).Kind, Well(screen).CommandId), Is.EqualTo(("puits-vide", (string)null)));
        }

        private static SiteView Well(IGameScreen screen)
        {
            return screen.View.Regions.Single(region => region.Id == "citadelle").Sites.Single(site => site.Kind.StartsWith("puits"));
        }

        private static GameData WithMerchantAndWell(GameData data)
        {
            OfferDefinition force = new OfferDefinition("force", 2, new Effect[] { new HeroGainsForce(1) });
            ChronicleDefinition chronicle = data.Definition.Chronicle with
            {
                Merchants = new[] { new MerchantDefinition("citadelle", new[] { force }) },
                Wells = new[] { new WellDefinition("citadelle", 3) }
            };
            return data with { Definition = data.Definition with { Chronicle = chronicle } };
        }

        private GameState Started()
        {
            return Game.Create(_data.Definition, new[] { "joueur-1" }, new SeededDice(1)).Snapshot();
        }

        private IGameScreen Resume(GameState state)
        {
            return new GameLauncher(_data, new MemorySaveStore { State = state }, () => 1).Resume();
        }
    }
}
