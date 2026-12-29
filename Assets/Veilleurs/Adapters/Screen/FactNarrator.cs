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
                    return $"{_names.Hero(moved.HeroId)} arrive : {_names.Region(moved.ToRegionId)}.";
                case MoveUndone undone:
                    return $"{_names.Hero(undone.HeroId)} revient : {_names.Region(undone.RegionId)}.";
                case CyclesSpent spent when spent.Overtime > 0:
                    return $"{_names.Hero(spent.HeroId)} force l'allure : {FrenchText.Count(spent.Overtime, "Cycle")} de plus.";
                case HeroWillpowerChanged willpower:
                    return $"{_names.Hero(willpower.HeroId)} : {Signed(willpower.Delta)} de volonté ({willpower.Willpower}).";
                case GoldChanged gold:
                    return $"{_names.Hero(gold.HeroId)} : {Signed(gold.Delta)} or ({gold.Gold}).";
                case GoldGiven coins:
                    return $"{_names.Hero(coins.HeroId)} donne {coins.Amount} or {FrenchText.To(_names.Hero(coins.ReceiverHeroId))}.";
                case OfferBought bought:
                    return $"{_names.Hero(bought.HeroId)} achète : {_names.Offer(bought.OfferId)}.";
                case WellDrunk drunk:
                    return $"{_names.Hero(drunk.HeroId)} boit au puits.";
                case HeroForceChanged force:
                    return $"{_names.Hero(force.HeroId)} : {Signed(force.Delta)} de force ({force.Force}).";
                case HeroFell fell:
                    return $"{_names.Hero(fell.HeroId)} s'effondre et quitte le combat.";
                case HeroDayEnded ended:
                    return $"{_names.Hero(ended.HeroId)} termine sa journée.";
                case NightFell night:
                    return $"La nuit tombe sur le jour {night.Day}.";
                case DayStarted day:
                    return $"L'aube se lève : jour {day.Day}.";
                case CreatureAppeared hidden when _names.IsHidden(hidden.RegionId):
                    return $"{_names.Creature(hidden.CreatureId)} apparaît quelque part dans la brume.";
                case CreatureAppeared appeared:
                    return $"{_names.Creature(appeared.CreatureId)} apparaît : {_names.Region(appeared.RegionId)}.";
                case CreatureMoved creature:
                    return March(creature);
                case CreatureReachedCitadel reached:
                    return $"{_names.CreatureByKey(reached.CreatureKey)} atteint le Cœur-Citadelle.";
                case ShieldBroken broken:
                    return $"Un bouclier de la Citadelle se brise. Il en reste {broken.Shields}.";
                case ShieldGained gained:
                    return $"La Citadelle gagne un bouclier. Elle en a {gained.Shields}.";
                case CreatureDefeated defeated:
                    return $"Victoire contre {FrenchText.Inside(_names.Creature(defeated.CreatureId))} !";
                case CreatureWillpowerChanged creatureWillpower:
                    return $"{_names.CreatureByKey(creatureWillpower.CreatureKey)} : {Signed(creatureWillpower.Delta)} de volonté ({creatureWillpower.Willpower}).";
                case CreatureForceChanged creatureForce:
                    return $"{_names.CreatureByKey(creatureForce.CreatureKey)} : {Signed(creatureForce.Delta)} de force ({creatureForce.Force}).";
                case BreachRumbled rumbled:
                    return $"Une brèche gronde : {_names.Region(rumbled.RegionId)}. Une créature en sortira cette nuit.";
                case BreachClosed closed:
                    return $"{_names.Hero(closed.HeroId)} referme la brèche : {_names.Region(closed.RegionId)}.";
                case RustAdvanced rust:
                    return $"La Rouille gagne du terrain : {rust.Rust}.";
                case FogRevealed fog:
                    return $"{_names.Hero(fog.HeroId)} dissipe le brouillard : {_names.Region(fog.RegionId)}.";
                case ItemAppeared item:
                    return $"{_names.Item(item.ItemId)} apparaît : {_names.Region(item.RegionId)}.";
                case ItemPicked picked:
                    return $"{_names.Hero(picked.HeroId)} {(_names.IsCompanion(picked.ItemId) ? "part avec" : "ramasse :")} {_names.Item(picked.ItemId)}.";
                case ItemReceived received:
                    return $"{_names.Hero(received.HeroId)} trouve : {_names.Item(received.ItemId)}.";
                case ItemDelivered delivered:
                    return $"{_names.Hero(delivered.HeroId)} remet : {_names.Item(delivered.ItemId)}.";
                case ItemDropped dropped:
                    return $"{_names.Hero(dropped.HeroId)} {(_names.IsCompanion(dropped.ItemId) ? "laisse sur place" : "dépose")} : {_names.Item(dropped.ItemId)}.";
                case CompanionFled fled:
                    return $"{_names.Item(fled.ItemId)} fuit une créature et se réfugie au Cœur-Citadelle.";
                case ItemGiven given:
                    return $"{_names.Hero(given.HeroId)} donne {FrenchText.To(_names.Hero(given.ReceiverHeroId))} : {_names.Item(given.ItemId)}.";
                case EventTriggered triggered:
                    StoryView story = _names.Event(triggered.EventId);
                    return story == null ? null : $"★ {story.Title}";
                case FightStarted fight:
                    return $"{_names.Hero(fight.HeroId)} attaque {FrenchText.Inside(_names.CreatureByKey(fight.CreatureKey))}.";
                case HeroJoinedFight joined:
                    return $"{_names.Hero(joined.HeroId)} rejoint le combat.";
                case HeroLeftFight left:
                    return $"{_names.Hero(left.HeroId)} se retire du combat.";
                case RoundStarted round:
                    return $"Round {round.Round}.";
                case HeroRolled rolled:
                    return Roll(rolled);
                case DieFlipped flipped:
                    return $"{_names.Hero(flipped.HeroId)} retourne un dé {FrenchText.Of(_names.Hero(flipped.TargetHeroId))} : {flipped.Value}.";
                case CreatureRolled creatureRoll:
                    return $"{_names.CreatureByKey(creatureRoll.CreatureKey)} lance {Dice(creatureRoll.Dice)}.";
                case RoundResolved resolved:
                    return $"Score : {resolved.HeroScore} pour les héros, {resolved.CreatureScore} pour la créature.";
                case FightEnded over:
                    return $"Plus personne au combat : {FrenchText.Inside(_names.CreatureByKey(over.CreatureKey))} récupère toute sa volonté.";
                case RewardOffered reward:
                    return $"Récompense à partager : {reward.Amount}.";
                default:
                    return null;
            }
        }

        private string March(CreatureMoved moved)
        {
            string name = _names.CreatureByKey(moved.CreatureKey);
            if (_names.IsHidden(moved.ToRegionId))
            {
                return _names.IsHidden(moved.FromRegionId) ? null : $"{name} disparaît dans la brume.";
            }

            return $"{name} {(_names.IsHidden(moved.FromRegionId) ? "sort de la brume" : "avance")} : {_names.Region(moved.ToRegionId)}.";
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
