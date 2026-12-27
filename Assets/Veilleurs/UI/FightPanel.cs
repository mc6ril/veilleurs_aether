using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Veilleurs.Adapters;

namespace Veilleurs.UI
{
    internal sealed class FightPanel
    {
        public VisualElement Root { get; } = Build.Box("combat");

        public void Show(FightView fight)
        {
            Root.Clear();
            Root.style.display = fight == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (fight == null)
            {
                return;
            }

            Root.Add(Build.Text(fight.Round > 0 ? $"Combat, round {fight.Round}" : "Combat", "sous-titre"));
            foreach (DiceRollView roll in fight.HeroRolls)
            {
                Root.Add(CreateRoll(roll.Name, roll.Dice, roll.Force));
            }

            Root.Add(CreateRoll(
                $"{fight.CreatureName} (volonté {fight.CreatureWillpower}/{fight.CreatureMaximumWillpower})",
                fight.CreatureDice,
                fight.CreatureForce));
            Root.Add(Build.Text(fight.Status, "statut"));
        }

        private static VisualElement CreateRoll(string name, IReadOnlyList<int> dice, int force)
        {
            VisualElement row = Build.Box("ligne", Build.Text(name, "nom-jet"));
            foreach (int value in dice)
            {
                row.Add(Build.Text(value.ToString(), "de"));
            }

            row.Add(Build.Text($"+ {force}", "texte"));
            return row;
        }
    }
}
