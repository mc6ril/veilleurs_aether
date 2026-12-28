using System.Linq;
using UnityEngine.UIElements;
using Veilleurs.Adapters;

namespace Veilleurs.UI
{
    internal sealed class RustTrack
    {
        private const int Start = 40;

        private int? _shownRust;

        public VisualElement Root { get; } = Build.Box("piste-rouille");

        public void Show(GameView view)
        {
            Root.Clear();
            Root.tooltip = $"La Rouille gagne une case chaque nuit et à chaque créature vaincue. À {view.RustLimit}, la partie est perdue. Un « ! » annonce un événement de l'histoire.";
            Root.Add(Build.Text("Rouille", "titre-piste"));
            for (int level = view.RustLimit; level >= 0; level--)
            {
                VisualElement cell = Build.Text(level == view.RustLimit ? "Fin" : level.ToString(), "cran");
                cell.EnableInClassList("cran-fatal", level == view.RustLimit);
                cell.EnableInClassList("cran-atteint", level < view.Rust);
                cell.EnableInClassList("cran-actuel", level == view.Rust);
                if (view.RustEvents.Contains(level))
                {
                    cell.Add(Build.Text("!", "cran-annonce"));
                }

                if (level == view.Rust && _shownRust < view.Rust)
                {
                    cell.AddToClassList("cran-bond");
                    cell.schedule.Execute(() => cell.RemoveFromClassList("cran-bond")).ExecuteLater(Start);
                }

                Root.Add(cell);
            }

            _shownRust = view.Rust;
        }
    }
}
