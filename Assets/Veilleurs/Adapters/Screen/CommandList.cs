using System;
using System.Collections.Generic;
using System.Linq;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    internal sealed class CommandList
    {
        private readonly GameNames _names;
        private readonly RegionGraph _graph;
        private readonly ActionPreview _preview;
        private readonly RewardDraft _draft;
        private readonly Action<GameAction> _send;
        private readonly Action _refresh;

        public CommandList(GameDefinition definition, GameNames names, RewardDraft draft, Action<GameAction> send, Action refresh)
        {
            _names = names;
            _graph = new RegionGraph(definition.Regions);
            _preview = new ActionPreview(definition);
            _draft = draft;
            _send = send;
            _refresh = refresh;
        }

        public IEnumerable<Command> For(GameState state, string selectedHeroId, string selectedRegionId)
        {
            if (state.Reward != null)
            {
                return ForReward(state);
            }

            return state.Fight != null
                ? state.Fight.Awaited.SelectMany(heroId => ForFight(state, heroId)).Concat(ForEveryone(state))
                : ForHero(state, state.Heroes.Single(hero => hero.Id == selectedHeroId), selectedRegionId);
        }

        private static string PlayerOf(GameState state, string heroId)
        {
            return state.Players.Single(player => player.HeroIds.Contains(heroId)).Id;
        }

        private IEnumerable<Command> ForReward(GameState state)
        {
            RewardState reward = state.Reward;
            foreach (string heroId in reward.HeroIds)
            {
                yield return new Command(
                    CommandIds.GivePoint(heroId),
                    $"+1 à {_names.Hero(heroId)} ({_draft.ShareOf(heroId)})",
                    () => Change(() => _draft.GivePoint(heroId)),
                    _draft.Given < reward.Amount);
            }

            yield return new Command(CommandIds.ResetShare, "Recommencer", () => Change(_draft.Reset), _draft.Given > 0);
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

        private IEnumerable<Command> ForHero(GameState state, HeroState hero, string selectedRegionId)
        {
            string player = PlayerOf(state, hero.Id);
            List<(Command Command, GameAction Action)> candidates = new List<(Command, GameAction)>();
            void Add(string id, string label, GameAction action)
            {
                candidates.Add((Sending(id, label, action), action));
            }

            if (selectedRegionId != null && selectedRegionId != hero.RegionId)
            {
                Add(CommandIds.Move, MoveLabel(hero, selectedRegionId), new MoveHero(player, hero.Id, selectedRegionId));
            }

            foreach (CreatureState creature in state.Creatures)
            {
                Add(CommandIds.Attack(creature.Key), $"Attaquer : {_names.Creature(creature.DefinitionId)}", new StartFight(player, hero.Id, creature.Key));
            }

            foreach (string itemId in state.Items.Select(item => item.ItemId).Distinct())
            {
                Add(CommandIds.Pick(itemId), $"Ramasser : {_names.Item(itemId)}", new PickItem(player, hero.Id, itemId));
            }

            foreach (string itemId in hero.Items.Distinct())
            {
                foreach (HeroState other in state.Heroes)
                {
                    Add(CommandIds.Give(itemId, other.Id), $"Donner à {_names.Hero(other.Id)} : {_names.Item(itemId)}", new GiveItem(player, hero.Id, itemId, other.Id));
                }

                Add(CommandIds.Drop(itemId), $"Déposer : {_names.Item(itemId)}", new DropItem(player, hero.Id, itemId));
            }

            Add(CommandIds.EndDay, "Terminer sa journée", new EndDay(player, hero.Id));
            return candidates.Where(candidate => _preview.IsAllowed(state, candidate.Action)).Select(candidate => candidate.Command).ToList();
        }

        private string MoveLabel(HeroState hero, string regionId)
        {
            int cost = _graph.CheapestPath(hero.RegionId, regionId).Sum(_graph.EntryCost);
            string name = _names.Region(regionId);
            if (cost <= hero.Cycles)
            {
                return $"Aller : {name} ({cost} Cycle(s))";
            }

            return _graph.AreNeighbors(hero.RegionId, regionId)
                ? $"Aller : {name} ({cost - hero.Cycles} Cycle(s) supplémentaire(s), {2 * (cost - hero.Cycles)} de volonté)"
                : $"Avancer vers : {name} ({cost} Cycles, il n'arrivera pas aujourd'hui)";
        }

        private Command Sending(string id, string label, GameAction action)
        {
            return new Command(id, label, () => _send(action));
        }
    }
}
