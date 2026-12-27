using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Veilleurs.Adapters;

namespace Veilleurs.UI
{
    public sealed class ErrorWindow
    {
        public ErrorWindow(VisualElement root, string message)
        {
            root.Clear();
            root.Add(Build.Box("voile", Build.Box("fenetre", Build.Text("Le jeu ne peut pas démarrer", "titre"), Build.Text(message, "texte"))));
        }
    }
}
