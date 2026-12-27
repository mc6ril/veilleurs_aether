using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Veilleurs.Adapters;

namespace Veilleurs.UI
{
    internal static class Build
    {
        public static VisualElement Box(string className, params VisualElement[] children)
        {
            VisualElement box = new VisualElement();
            box.AddToClassList(className);
            foreach (VisualElement child in children)
            {
                box.Add(child);
            }

            return box;
        }

        public static Label Text(string text, string className)
        {
            Label label = new Label(text);
            label.AddToClassList(className);
            return label;
        }

        public static Button Button(string id, string text, Action press, bool isEnabled = true)
        {
            Button button = new Button(press) { name = id, text = text };
            button.AddToClassList("bouton");
            button.SetEnabled(isEnabled);
            return button;
        }
    }
}
