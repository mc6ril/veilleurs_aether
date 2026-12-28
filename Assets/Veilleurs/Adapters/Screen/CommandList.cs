using System;
using System.Collections.Generic;
using System.Linq;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    internal sealed class CommandList
    {
        private readonly ChronicleDefinition _chronicle;
        private readonly GameNames _names;
        private readonly ActionPreview _preview;
        private readonly RewardDraft _draft;
        private readonly Action<GameAction> _send;
        private readonly Action _refresh;

        public CommandList(GameDefinition definition, GameNames names, RewardDraft draft, Action<GameAction> send, Action refresh)
        {
            _chronicle = definition.Chronicle;
            _names = names;
            _preview = new ActionPreview(definition);
            _draft = draft;
            _send = send;
            _refresh = refresh;
        }

        public IEnumerable<Command> For(GameState state, string selectedHeroId, string pendingRegionId)
        {
            if (state.Reward != null)
            {
                return ForReward(state);
            }

            return state.Fight != null
                ? state.Fight.Awaited.SelectMany(heroId => ForFight(state, heroId)).Concat(ForEveryone(state))
                : ForHero(state, state.Heroes.Single(hero => hero.Id == selectedHeroId), pendingRegionId);
        }

        private static string PlayerOf(GameState state, string heroId)
        {
            return state.Players.Single(player => player.HeroIds.Contains(heroId)).Id;
        }

        private IEnumerable<Command> ForReward(GameState state)
        {
            RewardState reward = state.Reward;
            bool isOpen = _draft.Given < reward.Amount;
            foreach (string heroId in reward.HeroIds)
            {
                yield return new Command(CommandIds.GivePoint(heroId), $"+1 volonté ({_draft.WillpowerOf(heroId)})", () => Change(() => _draft.GiveWillpower(heroId)), isOpen);
                if (_chronicle.UsesGold)
                {
                    yield return new Command(CommandIds.GiveCoin(heroId), $"+1 or ({_draft.GoldOf(heroId)})", () => Change(() => _draft.GiveGold(heroId)), isOpen);
                }
            }

            yield return new Command(CommandIds.SpreadWillpower, _chronicle.UsesGold ? "Le reste en volonté" : "Partager également", () => Change(() => _draft.SpreadWillpower(reward)), isOpen);
            if (_chronicle.UsesGold)
            {
                yield return new Command(CommandIds.SpreadGold, "Le reste en or", () => Change(() => _draft.SpreadGold(reward)), isOpen);
            }

            yield return new Command(CommandIds.ResetShare, "Refaire le partage", () => Change(_draft.Reset), _draft.Given > 0);
            yield return new Command(
                CommandIds.ConfirmShare,
                $"Valider ({_draft.Given} sur {reward.Amount})",
                () => _send(_draft.ToAction(PlayerOf(state, reward.HeroIds[0]), reward.HeroIds[0])),
                _draft.Given == reward.Amount);
        }

        private void Change(Action change)
        {
            change();
            _refresh();
        }

        private IEnumerable<Command> ForEveryone(GameState state)
        {
            List<string> awaited = state.Fight.Awaited.ToList();
            if (awaited.Count < 2)
            {
                yield break;
            }

            switch (state.Fight.Phase)
            {
                case FightPhase.Gathering:
                    yield return new Command(CommandIds.JoinAll, "Tous participent", () => awaited.ForEach(heroId => _send(new JoinFight(PlayerOf(state, heroId), heroId))));
                    break;
                case FightPhase.Deciding:
                    yield return new Command(CommandIds.ContinueAll, "Tous continuent", () => awaited.ForEach(heroId => _send(new ContinueFight(PlayerOf(state, heroId), heroId))));
                    break;
            }
        }

        private IEnumerable<Command> ForFight(GameState state, string heroId)
        {
            string player = PlayerOf(state, heroId);
            switch (state.Fight.Phase)
            {
                case FightPhase.Gathering:
                    yield return Sending(CommandIds.Join(heroId), "Participer", new JoinFight(player, heroId));
                    yield return Sending(CommandIds.Decline(heroId), "Rester à l'écart", new DeclineFight(player, heroId));
                    break;
                case FightPhase.Deciding:
                    yield return Sending(CommandIds.Continue(heroId), "Continuer", new ContinueFight(player, heroId));
                    yield return Sending(CommandIds.Leave(heroId), "Se retirer", new LeaveFight(player, heroId));
                    break;
                default:
                    foreach (HeroRollState roll in state.Fight.Rolls)
                    {
                        foreach (int index in Enumerable.Range(0, roll.Dice.Count).Where(index => DieFlip.IsAllowed(roll.Dice[index])))
                        {
                            yield return Sending(
                                CommandIds.Flip(roll.HeroId, index),
                                $"en {DieFlip.Opposite(roll.Dice[index])}",
                                new FlipDie(player, heroId, roll.HeroId, index));
                        }
                    }

                    yield return Sending(CommandIds.KeepDice, "Garder les dés", new KeepDice(player, heroId));
                    break;
            }
        }

        private IEnumerable<Command> ForHero(GameState state, HeroState hero, string pendingRegionId)
        {
            string player = PlayerOf(state, hero.Id);
            List<(Command Command, GameAction Action)> candidates = new List<(Command, GameAction)>();
            void Add(string id, string label, GameAction action)
            {
                candidates.Add((Sending(id, label, action), action));
            }

            if (pendingRegionId != null)
            {
                Add(CommandIds.Move, "Y aller quand même", new MoveHero(player, hero.Id, pendingRegionId));
            }

            foreach (CreatureState creature in state.Creatures)
            {
                Add(CommandIds.Attack(creature.Key), "Attaquer", new StartFight(player, hero.Id, creature.Key));
            }

            foreach (string itemId in state.Items.Select(item => item.ItemId).Distinct())
            {
                Add(CommandIds.Pick(itemId), _names.IsCompanion(itemId) ? "Emmener" : "Ramasser", new PickItem(player, hero.Id, itemId));
            }

            foreach (string itemId in hero.Items.Distinct())
            {
                bool isCompanion = _names.IsCompanion(itemId);
                foreach (HeroState other in state.Heroes)
                {
                    Add(CommandIds.Give(itemId, other.Id), $"{(isCompanion ? "Confier" : "Donner")} {FrenchText.To(_names.Hero(other.Id))}", new GiveItem(player, hero.Id, itemId, other.Id));
                }

                Add(CommandIds.Drop(itemId), isCompanion ? "Laisser ici" : "Déposer", new DropItem(player, hero.Id, itemId));
            }

            foreach (int amount in new[] { 1, hero.Gold }.Where(amount => amount > 0).Distinct())
            {
                foreach (HeroState other in state.Heroes)
                {
                    Add(CommandIds.GiveGold(other.Id, amount), $"Donner {amount} or {FrenchText.To(_names.Hero(other.Id))}", new GiveGold(player, hero.Id, amount, other.Id));
                }
            }

            if (state.UndoableMoves.Count > 0)
            {
                string moved = state.UndoableMoves[state.UndoableMoves.Count - 1].Id;
                Add(CommandIds.UndoMove, $"Annuler le trajet {FrenchText.Of(_names.Hero(moved))}", new UndoMove(PlayerOf(state, moved), moved));
            }

            Add(CommandIds.Drink, "Boire au puits", new DrinkWell(player, hero.Id));
            BreachDefinition breach = _chronicle.Breaches.FirstOrDefault(candidate => candidate.RegionId == hero.RegionId);
            if (breach != null)
            {
                int cost = BreachCost.Of(_chronicle, state, breach);
                int willpower = HeroCycles.OvertimeFor(hero, cost) * HeroCycles.OvertimeWillpowerCost;
                string price = FrenchText.Count(cost, "Cycle") + (willpower > 0 ? $", -{willpower} de volonté" : string.Empty);
                Add(CommandIds.CloseBreach, $"Refermer la brèche ({price})", new CloseBreach(player, hero.Id));
            }

            Add(CommandIds.EndDay, "Terminer la journée", new EndDay(player, hero.Id));
            return candidates.Where(candidate => _preview.IsAllowed(state, candidate.Action)).Select(candidate => candidate.Command)
                .Concat(OffersFor(state, hero, player)).ToList();
        }

        private IEnumerable<Command> OffersFor(GameState state, HeroState hero, string player)
        {
            foreach (OfferDefinition offer in _chronicle.Merchants.Where(merchant => merchant.RegionId == hero.RegionId && !hero.DayEnded)
                .SelectMany(merchant => merchant.Offers))
            {
                BuyOffer action = new BuyOffer(player, hero.Id, offer.Id);
                yield return new Command(
                    CommandIds.Buy(offer.Id),
                    $"Acheter {_names.Offer(offer.Id)} ({offer.Price} or)",
                    () => _send(action),
                    _preview.IsAllowed(state, action));
            }
        }

        private Command Sending(string id, string label, GameAction action)
        {
            return new Command(id, label, () => _send(action));
        }
    }
}
