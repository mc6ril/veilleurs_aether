#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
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
        private const string UnityAssistant = "com.unity.ai.assistant";

        private readonly List<string> _errors = new List<string>();
        private string _folder;
        private VisualElement _root;

        [UnitySetUp]
        public IEnumerator OpenScene()
        {
            _errors.Clear();
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += RecordError;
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
            Application.logMessageReceived -= RecordError;
            VeilleursApp.SaveFolder = null;
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }

            Assert.That(_errors, Is.Empty);
        }

        private void RecordError(string message, string stackTrace, LogType type)
        {
            bool isError = type == LogType.Error || type == LogType.Exception || type == LogType.Assert;
            if (isError && !stackTrace.Contains(UnityAssistant))
            {
                _errors.Add(message);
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

            VisualElement pawn = _root.Q("region-allee").parent.Q(className: "heros-archere");
            Assert.That(pawn, Is.Not.Null);
            Assert.That(pawn.resolvedStyle.backgroundImage.texture, Is.Not.Null);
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
            Assert.That(_root.Q(className: "creature-rampant").resolvedStyle.backgroundImage.texture, Is.Not.Null);
            yield return Click("aller");
            yield return Click("attaquer:rampant-foret");
            yield return Capture("combat");
            Assert.That(_root.Q(className: "de"), Is.Not.Null);

            yield return Click("retirer:lame");
            yield return Click("fermer-combat");

            Assert.That(_root.Q(className: "de"), Is.Null);
            Assert.That(_root.Q("attaquer:rampant-foret"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator Four_heroes_fight_and_a_die_is_flipped_by_clicking_it()
        {
            yield return Click("nouvelle-partie");
            yield return Click("fermer-recit");
            yield return Go("lame", "jardins");
            yield return Click("fermer-recit");
            foreach (string hero in new[] { "archere", "tisseur", "forgeron", "lame" })
            {
                yield return Go(hero, "foret");
            }

            yield return Click("attaquer:rampant-foret");
            yield return Capture("participants");
            yield return Click("participer:archere");
            yield return Click("participer:tisseur");
            yield return Click("participer:forgeron");
            yield return Capture("des");
            VisualElement die = _root.Q(className: "de-a-retourner");
            if (die != null)
            {
                yield return Click(die.name);
            }

            yield return Capture("round");
            Assert.That(_root.Q(className: "de-creature"), Is.Not.Null);
            Assert.That(_root.Q(className: "combat-fond").resolvedStyle.backgroundImage.texture, Is.Not.Null);
        }

        private IEnumerator Go(string heroId, string regionId)
        {
            yield return Click("heros-" + heroId);
            yield return Click("region-" + regionId);
            yield return Click("aller");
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
            yield return new WaitForSecondsRealtime(1.2f);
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
