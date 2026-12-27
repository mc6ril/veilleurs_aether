using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Veilleurs.Adapters;

namespace Veilleurs.UI
{
    internal sealed class HeroPanel
    {
        private const int OvertimePerDay = 3;

        private readonly IGameScreen _screen;

        public HeroPanel(IGameScreen screen)
        {
            _screen = screen;
        }

        public VisualElement Root { get; } = Build.Box("heros");

        public void Show(GameView view)
        {
            Root.Clear();
            foreach (HeroView hero in view.Heroes)
            {
                Root.Add(CreateCard(hero));
            }
        }

        private VisualElement CreateCard(HeroView hero)
        {
            Button card = new Button(() => _screen.SelectHero(hero.Id)) { name = "heros-" + hero.Id };
            card.AddToClassList("fiche");
            card.AddToClassList("bord-" + hero.Id);
            card.EnableInClassList("choisi", hero.IsSelected);
            card.EnableInClassList("termine", hero.DayEnded);
            card.Add(Build.Text(hero.Name, "nom-heros"));
            card.Add(Build.Text($"Volonté {hero.Willpower} · Force {hero.Force}", "texte"));
            card.Add(Build.Text(Time(hero), "texte"));
            card.Add(Build.Text(hero.RegionName, "discret"));
            if (hero.Items.Count > 0)
            {
                card.Add(Build.Text(string.Join(", ", hero.Items), "objets"));
            }

            if (hero.IsSelected)
            {
                card.Add(Build.Text(hero.Ability, "discret"));
            }

            return card;
        }

        private static string Time(HeroView hero)
        {
            return hero.DayEnded
                ? "Journée terminée"
                : $"Cycles {hero.Cycles} · Supplémentaires {OvertimePerDay - hero.OvertimeUsed}";
        }
    }
}
