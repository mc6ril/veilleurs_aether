using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Veilleurs.Adapters;

namespace Veilleurs.UI
{
    public sealed class GameWindow
    {
        private readonly VisualElement _root;
        private readonly IGameScreen _screen;
        private readonly Action _leave;
        private readonly MapPanel _map;
        private readonly HeroPanel _heroes;
        private readonly FightWindow _fight;
        private readonly Label _day = Build.Text(string.Empty, "etat");
        private readonly Label _rust = Build.Text(string.Empty, "etat");
        private readonly VisualElement _rustFill = Build.Box("rouille-pleine");
        private readonly Label _objective = Build.Text(string.Empty, "objectif");
        private readonly Label _details = Build.Text(string.Empty, "texte");
        private readonly Label _notice = Build.Text(string.Empty, "alerte");
        private readonly Label _prompt = Build.Text(string.Empty, "consigne");
        private readonly ScrollView _commands = new ScrollView();
        private readonly ScrollView _journal = new ScrollView();
        private readonly VisualElement _dialog = Build.Box("voile");

        public GameWindow(VisualElement root, IGameScreen screen, Action leave)
        {
            _root = root;
            _screen = screen;
            _leave = leave;
            _map = new MapPanel(screen);
            _heroes = new HeroPanel(screen);
            _fight = new FightWindow(screen);
            _commands.AddToClassList("commandes");
            _journal.AddToClassList("journal");
            Lay();
            screen.Changed += Show;
            Show();
        }

        private void Lay()
        {
            _root.Clear();
            _root.Add(Build.Box(
                "page",
                Build.Box("bandeau", _day, _rust, Build.Box("rouille", _rustFill), _objective, Build.Button("quitter", "Menu", Leave)),
                Build.Box(
                    "corps",
                    HeroColumn(),
                    Build.Box("centre", _map.Root),
                    Build.Box("colonne", Build.Box("cadre", _details), _notice, _prompt, _commands, Build.Text("Journal", "sous-titre"), _journal))));
            _root.Add(_fight.Root);
            _root.Add(_dialog);
        }

        private VisualElement HeroColumn()
        {
            VisualElement column = Build.Box("colonne", _heroes.Root);
            column.AddToClassList("colonne-heros");
            return column;
        }

        private void Leave()
        {
            _screen.Changed -= Show;
            _leave();
        }

        private void Show()
        {
            GameView view = _screen.View;
            _day.text = $"Jour {view.Day}";
            _rust.text = $"Rouille {view.Rust}/{view.RustLimit}";
            _rustFill.style.width = Length.Percent(100f * view.Rust / view.RustLimit);
            _objective.text = view.Objective;
            _details.text = view.RegionDetails;
            _notice.text = view.Notice;
            _prompt.text = view.Prompt;
            _prompt.style.display = view.Prompt.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _map.Show(view);
            _heroes.Show(view);
            _fight.Show(view);
            ShowCommands(view);
            ShowJournal(view);
            ShowDialog(view);
        }

        private void ShowCommands(GameView view)
        {
            _commands.Clear();
            foreach (CommandView command in view.Commands.Where(_ => view.Fight == null))
            {
                _commands.Add(CreateCommand(command));
            }
        }

        private Button CreateCommand(CommandView command)
        {
            return Build.Button(command.Id, command.Label, () => _screen.Press(command.Id), command.IsEnabled);
        }

        private void ShowJournal(GameView view)
        {
            _journal.Clear();
            foreach (string line in view.Journal.Reverse())
            {
                _journal.Add(Build.Text(line, "ligne-journal"));
            }
        }

        private void ShowDialog(GameView view)
        {
            _dialog.Clear();
            bool isEnded = view.End != GameEnd.None;
            bool hasStory = !isEnded && view.Story != null && view.Commands.Any(command => command.Id == CommandIds.CloseStory);
            _dialog.style.display = isEnded || hasStory ? DisplayStyle.Flex : DisplayStyle.None;
            if (isEnded)
            {
                _dialog.Add(Build.Box(
                    "fenetre",
                    Build.Text(view.End == GameEnd.Victory ? "Victoire" : "Défaite", "titre"),
                    Build.Text(view.EndText, "texte"),
                    Build.Text($"Jour {view.Day}, Rouille {view.Rust} sur {view.RustLimit}.", "discret"),
                    Build.Button("retour-menu", "Retour au menu", Leave)));
            }
            else if (hasStory)
            {
                _commands.Clear();
                VisualElement window = Build.Box("fenetre", Build.Text(view.Story.Title, "titre"), Build.Text(view.Story.Text, "texte"));
                window.Add(CreateCommand(view.Commands[0]));
                _dialog.Add(window);
            }
        }
    }
}
