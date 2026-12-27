using System.Linq;
using NUnit.Framework;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class EconomyScreenTests
    {
        private readonly GameData _data = WithMerchantAndWell(new GameDataReader(ProjectFiles.DataFolder).Read("tutoriel"));

        [Test]
        public void R12_2_The_reward_can_go_to_the_purse_even_for_a_lone_winner()
        {
            GameState state = Started();
            state.Reward = new RewardState { Amount = 3, HeroIds = { "lame" } };
            IGameScreen screen = Resume(state);
            ScreenPlayer player = new ScreenPlayer(screen);

            player.Press(CommandIds.ResetShare);
            player.Press(CommandIds.GiveGold);
            player.Press(CommandIds.GiveGold);
            player.Press(CommandIds.GivePoint("lame"));
            player.Press(CommandIds.ConfirmShare);

            Assert.That(screen.View.Gold, Is.EqualTo(2));
            Assert.That(screen.View.Heroes.Single(hero => hero.Id == "lame").Willpower, Is.EqualTo(8));
        }

        [TestCase(1, false)]
        [TestCase(2, true)]
        public void R12_3_The_offers_are_shown_to_a_hero_at_the_merchant(int gold, bool isEnabled)
        {
            GameState state = Started();
            state.Gold = gold;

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
