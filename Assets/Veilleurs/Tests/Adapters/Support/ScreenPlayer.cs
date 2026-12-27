using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class ScreenPlayer
    {
        private readonly IGameScreen _screen;

        public ScreenPlayer(IGameScreen screen)
        {
            _screen = screen;
        }

        public void ReadEverything()
        {
            while (_screen.View.Commands.Any(IsReading))
            {
                _screen.Press(_screen.View.Commands.First(IsReading).Id);
            }
        }

        public void Play(GameAction action)
        {
            if (action is ShareReward share)
            {
                Press(CommandIds.ResetShare);
                foreach (KeyValuePair<string, int> part in share.Shares)
                {
                    for (int point = 0; point < part.Value; point++)
                    {
                        Press(CommandIds.GivePoint(part.Key));
                    }
                }

                for (int point = 0; point < share.Gold; point++)
                {
                    Press(CommandIds.GiveGold);
                }

                Press(CommandIds.ConfirmShare);
                return;
            }

            if (!(action is FightAnswer))
            {
                _screen.SelectHero(action.HeroId);
            }

            if (action is MoveHero move)
            {
                _screen.SelectRegion(move.RegionId);
                if (_screen.View.Commands.Any(command => command.Id == CommandIds.Move))
                {
                    Press(CommandIds.Move);
                }

                return;
            }

            Press(IdOf(action));
        }

        public void Press(string commandId)
        {
            Assert.That(_screen.View.Commands.Select(command => command.Id), Does.Contain(commandId));
            _screen.Press(commandId);
        }

        private static bool IsReading(CommandView command)
        {
            return command.Id == CommandIds.CloseStory || command.Id == CommandIds.CloseFight;
        }

        private static string IdOf(GameAction action)
        {
            switch (action)
            {
                case EndDay _:
                    return CommandIds.EndDay;
                case PickItem pick:
                    return CommandIds.Pick(pick.ItemId);
                case StartFight start:
                    return CommandIds.Attack(start.CreatureKey);
                case JoinFight join:
                    return CommandIds.Join(join.HeroId);
                case DeclineFight decline:
                    return CommandIds.Decline(decline.HeroId);
                case ContinueFight goOn:
                    return CommandIds.Continue(goOn.HeroId);
                case LeaveFight leave:
                    return CommandIds.Leave(leave.HeroId);
                case FlipDie flip:
                    return CommandIds.Flip(flip.TargetHeroId, flip.DieIndex);
                case BuyOffer buy:
                    return CommandIds.Buy(buy.OfferId);
                case DrinkWell _:
                    return CommandIds.Drink;
                case CloseBreach _:
                    return CommandIds.CloseBreach;
                case KeepDice _:
                    return CommandIds.KeepDice;
                default:
                    throw new NotSupportedException(action.GetType().Name);
            }
        }
    }
}
