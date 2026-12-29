#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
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
            Assert.That(_root.Q("reprendre-tutoriel"), Is.Null);
            yield return Click("nouvelle-partie-tutoriel");
            yield return Click("fermer-recit");
            yield return Click("heros-archere");
            yield return Click("region-allee");
            yield return Capture("lanterne");
            yield return Click("fermer-recit");
            Assert.That(File.Exists(Path.Combine(_folder, "partie-poc.json")), Is.True);
            yield return Capture("jeu", "region-laboratoires");
            yield return Capture("infobulle", "journal");
            yield return Hover("journal");
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.That(_root.Q(className: "infobulle").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            yield return Click("region-chaussee");
            yield return Click("action-annuler-deplacement");
            Assert.That(_root.Q("region-allee").parent.Q(className: "heros-archere"), Is.Not.Null);

            yield return Click("quitter");
            yield return Click("reprendre-tutoriel");

            VisualElement pawn = _root.Q("region-allee").parent.Q(className: "heros-archere");
            Assert.That(pawn, Is.Not.Null);
            Assert.That(pawn.resolvedStyle.backgroundImage.texture, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator A_move_that_costs_willpower_is_confirmed_on_the_map()
        {
            yield return Click("nouvelle-partie-tutoriel");
            yield return Click("fermer-recit");
            yield return Go("lame", "foret");
            yield return Go("lame", "citadelle");
            yield return Go("lame", "sentier");
            yield return Capture("confirmation");
            yield return Click("aller");
            Assert.That(_root.Q("region-sentier").parent.Q(className: "heros-lame"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator A_hero_fights_and_retreats_by_clicking()
        {
            yield return Click("nouvelle-partie-tutoriel");
            yield return Capture("introduction");
            yield return Click("fermer-recit");
            yield return Go("lame", "allee");
            yield return Click("fermer-recit");
            yield return Click("region-jardins");
            yield return Capture("recit");
            yield return Click("fermer-recit");
            Assert.That(_root.Q(className: "creature-rampant"), Is.Null);
            yield return Capture("region", "region-foret");
            yield return Click("region-foret");
            yield return Capture("debusque");
            yield return Click("fermer-recit");
            Assert.That(_root.Q(className: "creature-rampant").resolvedStyle.backgroundImage.texture, Is.Not.Null);
            yield return Capture("attaque");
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
            yield return Click("nouvelle-partie-tutoriel");
            yield return Click("fermer-recit");
            yield return Go("lame", "allee");
            yield return Click("fermer-recit");
            yield return Go("lame", "jardins");
            yield return Click("fermer-recit");
            foreach (string hero in new[] { "archere", "tisseur", "forgeron", "lame" })
            {
                yield return Go(hero, "foret");
                yield return CloseStories();
            }

            yield return Click("attaquer:rampant-foret");
            yield return Capture("participants");
            yield return Click("tous-participent");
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

        [UnityTest]
        public IEnumerator The_first_chronicle_is_played_by_clicking()
        {
            yield return Capture("accueil");
            yield return Click("nouvelle-partie-chronique-1");
            yield return Capture("chronique-introduction");
            yield return Click("fermer-recit");
            yield return Capture("chronique-carte");
            yield return Go("lame", "port");
            yield return Capture("chronique-port");
            yield return Click("fermer-recit");
            yield return Capture("chronique-marchand");
            Assert.That(_root.Q("action-acheter:force").enabledSelf, Is.False);

            yield return Go("tisseur", "sanctuaire");
            yield return Capture("chronique-edric");
            yield return Click("fermer-recit");
            yield return Capture("chronique-puits", "region-jardins");
            yield return Click("boire");
            Assert.That(_root.Q("boire"), Is.Null);
            yield return Click("ramasser:edric");
            yield return Capture("chronique-escorte", "objet-edric");
            Assert.That(_root.Q(className: "compagnon-edric").resolvedStyle.backgroundImage.texture, Is.Not.Null);

            yield return Go("forgeron", "jardins");
            yield return Capture("chronique-breche");
            yield return Click("refermer-breche");
            yield return Click("fermer-recit");
            yield return Capture("chronique-fermee", "region-gouffres");
            Assert.That(_root.Q(className: "terrain-chronique-1"), Is.Not.Null);
            Assert.That(File.Exists(Path.Combine(_folder, "partie-chronique-1.json")), Is.True);
            Assert.That(File.Exists(Path.Combine(_folder, "partie-poc.json")), Is.False);
        }

        [UnityTest]
        public IEnumerator A_reward_is_shared_and_gold_changes_hands_by_clicking()
        {
            yield return Click("nouvelle-partie-chronique-1");
            yield return Click("fermer-recit");
            yield return Go("lame", "quais");
            yield return Click("quitter");
            ChangeSave("(\"rampant-quais\".*?)\"roseliere\"", "$1\"citadelle\"");
            ChangeSave("(\"Force\":\\s*)2", "${1}30");
            yield return Click("reprendre-chronique-1");
            yield return Click("heros-forgeron");
            yield return Click("attaquer:rampant-quais");
            yield return Click("participer:archere");
            yield return Click("refuser:tisseur");
            yield return Capture("coup", wait: 1.1f);
            yield return Capture("partage");
            yield return Click("piece:forgeron");
            yield return Click("tout-en-or");
            yield return Capture("partage-fini");
            yield return Click("valider-partage");
            yield return Click("fermer-combat");

            yield return Click("or-forgeron");
            yield return Capture("or");
            yield return Click("donner-or:archere:2");
            Assert.That(_root.Q<Button>("or-archere").text, Is.EqualTo("4 or"));
        }

        [UnityTest]
        public IEnumerator The_road_of_a_creature_is_told_when_hovering_it()
        {
            yield return Click("nouvelle-partie-chronique-1");
            yield return Click("fermer-recit");
            yield return Go("lame", "quais");
            yield return Click("quitter");
            ChangeSave("(\"rampant-quais\".*?\"Immobile\":\\s*)true", "$1false");
            yield return Click("reprendre-chronique-1");
            yield return Capture("trajet");
            yield return Capture("trajet-survol", "region-roseliere");

            yield return Hover("region-roseliere");
            Assert.That(_root.Q(className: "fiche-region").Q<Label>(className: "texte").text, Does.Contain("Cette nuit"));
        }

        [UnityTest]
        public IEnumerator Effects_are_played_on_the_map_then_disappear()
        {
            yield return Click("nouvelle-partie-chronique-1");
            yield return Click("fermer-recit");
            yield return Go("lame", "quais");
            yield return Click("quitter");
            ChangeSave("\"Creatures\":\\s*\\[", "\"Creatures\": [{\"Key\":\"intrus\",\"DefinitionId\":\"rampant\",\"RegionId\":\"allee\",\"Willpower\":8},");
            yield return Click("reprendre-chronique-1");
            foreach (string hero in new[] { "lame", "archere", "tisseur", "forgeron" })
            {
                yield return Click("heros-" + hero);
                yield return Click("action-fin-journee");
            }

            yield return Click("fermer-recit");
            Assert.That(_root.Q(className: "effet-bris"), Is.Not.Null);
            yield return Capture("effet-bouclier", wait: 0.15f);
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(_root.Q(className: "effet"), Is.Null);
        }

        [UnityTest]
        public IEnumerator R11_3_The_mist_parts_when_a_hero_reveals_it()
        {
            yield return Click("nouvelle-partie-tutoriel");
            yield return Click("fermer-recit");
            Assert.That(_root.Q("brume-allee"), Is.Not.Null);
            yield return Go("lame", "allee");
            yield return CloseStories();
            yield return Capture("brume-dissipee", wait: 0.6f);
            yield return new WaitForSecondsRealtime(2.2f);

            Assert.That(_root.Q("brume-allee"), Is.Null);
            Assert.That(_root.Q(className: "brume"), Is.Not.Null);
        }

        private IEnumerator CloseStories()
        {
            while (_root.Q("fermer-recit") != null)
            {
                yield return Click("fermer-recit");
            }
        }

        private void ChangeSave(string pattern, string replacement)
        {
            string path = Path.Combine(_folder, "partie-chronique-1.json");
            string save = File.ReadAllText(path);
            string changed = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.Singleline).Replace(save, replacement);
            Assert.That(changed, Is.Not.EqualTo(save));
            File.WriteAllText(path, changed);
        }

        private IEnumerator Go(string heroId, string regionId)
        {
            yield return Click("heros-" + heroId);
            yield return Click("region-" + regionId);
        }

        private IEnumerator Hover(string name)
        {
            yield return null;
            yield return null;
            using (PointerMoveEvent move = PointerMoveEvent.GetPooled(MouseAt(_root.Q(name).worldBound.center, EventType.MouseMove)))
            {
                _root.panel.visualTree.SendEvent(move);
            }

            yield return null;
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

        private IEnumerator Capture(string name, string hovered = null, float wait = 1.2f)
        {
            string folder = Environment.GetEnvironmentVariable("VEILLEURS_CAPTURES");
            if (string.IsNullOrEmpty(folder))
            {
                yield break;
            }

            PanelSettings panel = UnityEngine.Object.FindAnyObjectByType<UIDocument>().panelSettings;
            yield return new WaitForSecondsRealtime(wait);
            RenderTexture texture = new RenderTexture(1440, 900, 24);
            panel.targetTexture = texture;
            if (hovered != null)
            {
                yield return Hover(hovered);
                yield return new WaitForSecondsRealtime(0.7f);
            }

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
