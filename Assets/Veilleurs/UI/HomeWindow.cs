using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using Veilleurs.Adapters;

namespace Veilleurs.UI
{
    public sealed class HomeWindow
    {
        public HomeWindow(VisualElement root, IReadOnlyList<IGameLauncher> launchers, Action<IGameScreen> open)
        {
            root.Clear();
            VisualElement panel = Build.Box("fenetre", Build.Text("Les Veilleurs d'Æther", "titre"));
            foreach (IGameLauncher launcher in launchers)
            {
                panel.Add(CreateChapter(launcher, open));
            }

            root.Add(Build.Box("accueil", Build.Box("combat-fond")));
            root.Add(Build.Box("voile", panel));
        }

        private static VisualElement CreateChapter(IGameLauncher launcher, Action<IGameScreen> open)
        {
            VisualElement chapter = Build.Box("chapitre", Build.Text(launcher.Chapter, "discret"), Build.Text(launcher.Title, "sous-titre"));
            if (launcher.CanResume)
            {
                chapter.Add(Build.Button("reprendre-" + launcher.ChronicleId, "Reprendre la partie", () => open(launcher.Resume())));
            }

            Button start = Build.Button(
                "nouvelle-partie-" + launcher.ChronicleId,
                launcher.CanResume ? "Nouvelle partie (remplace la partie en cours)" : "Nouvelle partie",
                () => open(launcher.NewGame()));
            start.EnableInClassList("bouton-discret", launcher.CanResume);
            chapter.Add(start);
            return chapter;
        }
    }
}
