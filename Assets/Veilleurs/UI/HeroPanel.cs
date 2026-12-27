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

            foreach (HeroView hero in view.Heroes.Where(hero => hero.IsSelected))
            {
                Root.Add(Build.Box(
                    "detail-heros",
                    Build.Text($"{hero.Name}, {hero.RegionName}", "nom-heros"),
                    Build.Text(hero.Ability, "discret")));
            }
        }

        private VisualElement CreateCard(HeroView hero)
        {
            Button card = new Button(() => _screen.SelectHero(hero.Id)) { name = "heros-" + hero.Id };
            card.AddToClassList("fiche");
            card.EnableInClassList("choisi", hero.IsSelected);
            card.EnableInClassList("termine", hero.DayEnded);

            VisualElement picture = Build.Box(
                "image-carte",
                Build.Text(hero.Force.ToString(), "force"),
                Build.Text(hero.Willpower.ToString(), "volonte"));
            picture.AddToClassList("carte-" + hero.Id);
            card.Add(picture);
            card.Add(Build.Text(hero.Name, "nom-heros"));
            card.Add(Build.Text(Time(hero), "discret"));
            if (hero.Items.Count > 0)
            {
                card.Add(Build.Text(string.Join(", ", hero.Items), "objets"));
            }

            return card;
        }

        private static string Time(HeroView hero)
        {
            return hero.DayEnded
                ? "Journée terminée"
                : $"Cycles {hero.Cycles} · Supp. {OvertimePerDay - hero.OvertimeUsed}";
        }
    }
}
