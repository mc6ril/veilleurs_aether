#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Veilleurs.Bootstrap;

namespace Veilleurs.Play.Tests
{
    public sealed class PocSceneTests
    {
        private string _folder;
        private VisualElement _root;

        [UnitySetUp]
        public IEnumerator OpenScene()
        {
            _folder = Path.Combine(Path.GetTempPath(), "veilleurs-" + Guid.NewGuid().ToString("N"));
            VeilleursApp.SaveFolder = _folder;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Veilleurs/Scenes/Poc.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            _root = UnityEngine.Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
        }

        [TearDown]
        public void Clean()
        {
            VeilleursApp.SaveFolder = null;
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        [UnityTest]
        public IEnumerator A_game_starts_moves_a_hero_and_can_be_resumed_by_clicking()
        {
            Assert.That(_root.Q("reprendre"), Is.Null);
            yield return Click("nouvelle-partie");
            yield return Click("fermer-recit");
            yield return Click("heros-archere");
            yield return Click("region-allee");
            yield return Click("aller");
            Assert.That(File.Exists(Path.Combine(_folder, "partie-poc.json")), Is.True);
            yield return Capture("jeu");

            yield return Click("quitter");
            yield return Click("reprendre");

            Assert.That(_root.Q("region-allee").parent.Q(className: "heros-archere"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator A_hero_fights_and_retreats_by_clicking()
        {
            yield return Click("nouvelle-partie");
            yield return Capture("introduction");
            yield return Click("fermer-recit");
            yield return Click("heros-lame");
            yield return Click("region-jardins");
            yield return Click("aller");
            yield return Capture("recit");
            yield return Click("fermer-recit");
            yield return Click("region-foret");
            yield return Capture("region");
            yield return Click("aller");
            yield return Click("attaquer:rampant-foret");
            yield return Capture("combat");
            Assert.That(_root.Q(className: "de"), Is.Not.Null);

            yield return Click("retirer:lame");
            yield return Click("fermer-combat");

            Assert.That(_root.Q(className: "de"), Is.Null);
            Assert.That(_root.Q("attaquer:rampant-foret"), Is.Not.Null);
        }

        private IEnumerator Click(string name)
        {
            yield return null;
            yield return null;
            VisualElement target = _root.Q(name);
            Assert.That(target, Is.Not.Null, name);
            Vector2 center = target.worldBound.center;
            using (PointerDownEvent down = PointerDownEvent.GetPooled(MouseAt(center, EventType.MouseDown)))
            {
                _root.panel.visualTree.SendEvent(down);
            }

            yield return null;
            using (PointerUpEvent up = PointerUpEvent.GetPooled(MouseAt(center, EventType.MouseUp)))
            {
                _root.panel.visualTree.SendEvent(up);
            }

            yield return null;
        }

        private static Event MouseAt(Vector2 position, EventType type)
        {
            return new Event { type = type, mousePosition = position, button = 0, clickCount = 1 };
        }

        private IEnumerator Capture(string name)
        {
            string folder = Environment.GetEnvironmentVariable("VEILLEURS_CAPTURES");
            if (string.IsNullOrEmpty(folder))
            {
                yield break;
            }

            PanelSettings panel = UnityEngine.Object.FindAnyObjectByType<UIDocument>().panelSettings;
            RenderTexture texture = new RenderTexture(1440, 900, 24);
            panel.targetTexture = texture;
            yield return null;
            yield return null;
            yield return null;
            RenderTexture.active = texture;
            Texture2D image = new Texture2D(1440, 900, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1440, 900), 0, 0);
            RenderTexture.active = null;
            panel.targetTexture = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            yield return null;
        }
    }
}
#endif
