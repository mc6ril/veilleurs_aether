using System.Linq;
using UnityEngine.UIElements;
using Veilleurs.Adapters;

namespace Veilleurs.UI
{
    internal sealed class RustTrack
    {
        public VisualElement Root { get; } = Build.Box("piste-rouille");

        public void Show(GameView view)
        {
            Root.Clear();
            Root.tooltip = $"La Rouille gagne une case chaque nuit, à chaque créature vaincue et à chaque créature qui atteint le Cœur-Citadelle. À {view.RustLimit}, la partie est perdue. Un « ! » annonce un événement de l'histoire.";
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

                Root.Add(cell);
            }
        }
    }
}
