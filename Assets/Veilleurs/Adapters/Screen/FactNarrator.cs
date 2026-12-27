using System.Collections.Generic;
using System.Linq;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    internal sealed class FactNarrator
    {
        private readonly GameNames _names;

        public FactNarrator(GameNames names)
        {
            _names = names;
        }

        public string Tell(Fact fact)
        {
            switch (fact)
            {
                case HeroMoved moved:
                    return $"{_names.Hero(moved.HeroId)} entre : {_names.Region(moved.ToRegionId)}.";
                case MoveUndone undone:
                    return $"{_names.Hero(undone.HeroId)} revient : {_names.Region(undone.RegionId)}.";
                case CyclesSpent spent when spent.Overtime > 0:
                    return $"{_names.Hero(spent.HeroId)} utilise {spent.Overtime} Cycle(s) supplémentaire(s).";
                case HeroWillpowerChanged willpower:
                    return $"{_names.Hero(willpower.HeroId)} : {Signed(willpower.Delta)} de volonté ({willpower.Willpower}).";
                case HeroForceChanged force:
                    return $"{_names.Hero(force.HeroId)} : {Signed(force.Delta)} de force ({force.Force}).";
                case HeroFell fell:
                    return $"{_names.Hero(fell.HeroId)} tombe et quitte le combat.";
                case HeroDayEnded ended:
                    return $"{_names.Hero(ended.HeroId)} termine sa journée.";
                case NightFell night:
                    return $"— Nuit du jour {night.Day} —";
                case DayStarted day:
                    return $"— Jour {day.Day} —";
                case CreatureAppeared appeared:
                    return $"{_names.Creature(appeared.CreatureId)} apparaît : {_names.Region(appeared.RegionId)}.";
                case CreatureMoved creature:
                    return $"{_names.CreatureByKey(creature.CreatureKey)} avance : {_names.Region(creature.ToRegionId)}.";
                case CreatureReachedCitadel reached:
                    return $"{_names.CreatureByKey(reached.CreatureKey)} atteint le Cœur-Citadelle.";
                case CreatureDefeated defeated:
                    return $"{_names.Creature(defeated.CreatureId)} est vaincu(e).";
                case CreatureWillpowerChanged creatureWillpower:
                    return $"{_names.CreatureByKey(creatureWillpower.CreatureKey)} : {Signed(creatureWillpower.Delta)} de volonté ({creatureWillpower.Willpower}).";
                case RustAdvanced rust:
                    return $"La Rouille avance : {rust.Rust}.";
                case FogRevealed fog:
                    return $"{_names.Hero(fog.HeroId)} dissipe le brouillard : {_names.Region(fog.RegionId)}.";
                case ItemAppeared item:
                    return $"{_names.Item(item.ItemId)} apparaît : {_names.Region(item.RegionId)}.";
                case ItemPicked picked:
                    return $"{_names.Hero(picked.HeroId)} ramasse : {_names.Item(picked.ItemId)}.";
                case ItemReceived received:
                    return $"{_names.Hero(received.HeroId)} trouve : {_names.Item(received.ItemId)}.";
                case ItemDropped dropped:
                    return $"{_names.Hero(dropped.HeroId)} dépose : {_names.Item(dropped.ItemId)}.";
                case ItemGiven given:
                    return $"{_names.Hero(given.HeroId)} donne à {_names.Hero(given.ReceiverHeroId)} : {_names.Item(given.ItemId)}.";
                case EventTriggered triggered:
                    return $"★ {_names.Event(triggered.EventId).Title}";
                case FightStarted fight:
                    return $"{_names.Hero(fight.HeroId)} attaque {_names.CreatureByKey(fight.CreatureKey)}.";
                case HeroJoinedFight joined:
                    return $"{_names.Hero(joined.HeroId)} rejoint le combat.";
                case HeroLeftFight left:
                    return $"{_names.Hero(left.HeroId)} se retire du combat.";
                case RoundStarted round:
                    return $"Round {round.Round}.";
                case HeroRolled rolled:
                    return Roll(rolled);
                case DieFlipped flipped:
                    return $"{_names.Hero(flipped.HeroId)} retourne un dé de {_names.Hero(flipped.TargetHeroId)} : {flipped.Value}.";
                case CreatureRolled creatureRoll:
                    return $"{_names.CreatureByKey(creatureRoll.CreatureKey)} lance {Dice(creatureRoll.Dice)}.";
                case RoundResolved resolved:
                    return $"Héros {resolved.HeroScore} contre {resolved.CreatureScore}.";
                case FightEnded over:
                    return $"Plus aucun héros : {_names.CreatureByKey(over.CreatureKey)} récupère toute sa volonté.";
                case RewardOffered reward:
                    return $"{reward.Amount} de volonté à partager.";
                default:
                    return null;
            }
        }

        private static string Signed(int value)
        {
            return value > 0 ? "+" + value : value.ToString();
        }

        private static string Dice(IEnumerable<int> dice)
        {
            return string.Join(", ", dice);
        }

        private string Roll(HeroRolled rolled)
        {
            bool rerolled = !rolled.FirstDice.SequenceEqual(rolled.Dice);
            return $"{_names.Hero(rolled.HeroId)} lance {Dice(rolled.FirstDice)}" + (rerolled ? $", puis relance : {Dice(rolled.Dice)}." : ".");
        }
    }
}
