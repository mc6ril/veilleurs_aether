using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;
using Veilleurs.Adapters;

namespace Veilleurs.UI
{
    internal sealed class TimeTrack
    {
        private readonly IGameScreen _screen;
        private readonly List<VisualElement> _cells = new List<VisualElement>();
        private int _selectedPosition;
        private int _cyclesPerDay;

        public TimeTrack(IGameScreen screen)
        {
            _screen = screen;
        }

        public VisualElement Root { get; } = Build.Box("piste-temps");

        public void Show(GameView view)
        {
            Root.Clear();
            _cells.Clear();
            _cyclesPerDay = view.CyclesPerDay;
            AddCell("Aube", "case-aube", $"Chaque matin, les héros partent d'ici avec {view.CyclesPerDay} Cycles. Chaque pas et chaque round de combat les fait avancer d'une case.");
            for (int cycle = 1; cycle <= view.CyclesPerDay; cycle++)
            {
                AddCell(cycle.ToString(), "case-jour", $"Cycle {cycle} de la journée. Le portrait montre où en est chaque héros.");
            }

            for (int overtime = 1; overtime <= view.OvertimePerDay; overtime++)
            {
                AddCell($"-{view.OvertimeWillpowerCost} volonté", "case-supplementaire", $"La journée est finie, mais un héros peut forcer l'allure. Chaque case rouge lui coûte {view.OvertimeWillpowerCost} de volonté.");
            }

            AddCell("Nuit", "case-nuit", "Les héros qui ont terminé leur journée. Quand les quatre y sont, la nuit tombe : les créatures avancent, puis la Rouille.");
            foreach (HeroView hero in view.Heroes)
            {
                int position = PositionOf(hero);
                _cells[position].Q(className: "marqueurs").Add(CreateMarker(hero));
                if (hero.IsSelected)
                {
                    _selectedPosition = position;
                }
            }
        }

        public void Preview(MoveView move)
        {
            for (int index = 0; index < _cells.Count; index++)
            {
                int step = index - _selectedPosition;
                bool isUsed = move != null && step > 0 && step <= move.Cycles + move.Overtime;
                _cells[index].EnableInClassList("prevue", isUsed && index <= _cyclesPerDay);
                _cells[index].EnableInClassList("prevue-chere", isUsed && index > _cyclesPerDay);
            }
        }

        private void AddCell(string text, string className, string explanation)
        {
            VisualElement cell = Build.Box("case", Build.Text(text, "numero-case"), Build.Box("marqueurs"));
            cell.AddToClassList(className);
            cell.tooltip = explanation;
            _cells.Add(cell);
            Root.Add(cell);
        }

        private int PositionOf(HeroView hero)
        {
            return hero.DayEnded ? _cells.Count - 1 : _cyclesPerDay - hero.Cycles + hero.OvertimeUsed;
        }

        private VisualElement CreateMarker(HeroView hero)
        {
            Button marker = new Button(() => _screen.SelectHero(hero.Id)) { tooltip = hero.Name };
            marker.AddToClassList("marqueur");
            marker.AddToClassList("carte-" + hero.Id);
            marker.AddToClassList("contour-" + hero.Id);
            marker.EnableInClassList("marqueur-choisi", hero.IsSelected);
            return marker;
        }
    }
}
