using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Veilleurs.Adapters;

namespace Veilleurs.UI
{
    public sealed class HomeWindow
    {
        public HomeWindow(VisualElement root, IGameLauncher launcher, Action<IGameScreen> open)
        {
            root.Clear();
            VisualElement panel = Build.Box(
                "fenetre",
                Build.Text("Les Veilleurs d'Æther", "titre"),
                Build.Text(launcher.Title, "sous-titre"));
            if (launcher.CanResume)
            {
                panel.Add(Build.Button("reprendre", "Reprendre la partie", () => open(launcher.Resume())));
            }

            panel.Add(Build.Button(
                "nouvelle-partie",
                launcher.CanResume ? "Nouvelle partie (remplace la partie en cours)" : "Nouvelle partie",
                () => open(launcher.NewGame())));
            root.Add(Build.Box("accueil", Build.Box("combat-fond")));
            root.Add(Build.Box("voile", panel));
        }
    }
}
