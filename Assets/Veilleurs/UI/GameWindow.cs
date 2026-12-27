using System;
using System.Linq;
using UnityEngine.UIElements;
using Veilleurs.Adapters;

namespace Veilleurs.UI
{
    public sealed class GameWindow
    {
        private const int BannerDuration = 1800;
        private const int RecentLines = 2;

        private readonly VisualElement _root;
        private readonly IGameScreen _screen;
        private readonly Action _leave;
        private readonly MapPanel _map;
        private readonly HeroPanel _heroes;
        private readonly TimeTrack _time;
        private readonly RustTrack _rust = new RustTrack();
        private readonly FightWindow _fight;
        private readonly Label _day = Build.Text(string.Empty, "jour");
        private readonly Label _cycles = Build.Text(string.Empty, "nombre-cycles");
        private readonly Label _cyclesOwner = Build.Text(string.Empty, "discret");
        private readonly Label _objectiveName = Build.Text(string.Empty, "sous-titre");
        private readonly Label _objectiveText = Build.Text(string.Empty, "texte");
        private readonly VisualElement _objective;
        private readonly ScrollView _journal = new ScrollView();
        private readonly Label _recent = Build.Text(string.Empty, "derniers-faits");
        private readonly Label _notice = Build.Text(string.Empty, "alerte");
        private readonly Label _purse = Build.Text(string.Empty, "bourse");
        private readonly Label _banner = Build.Text(string.Empty, "annonce");
        private readonly VisualElement _dialog = Build.Box("voile");
        private ObjectiveView _knownObjective;
        private int _knownDay;
        private Tooltips _tooltips;

        public GameWindow(VisualElement root, IGameScreen screen, Action leave)
        {
            _root = root;
            _screen = screen;
            _leave = leave;
            _time = new TimeTrack(screen);
            _map = new MapPanel(screen, _time.Preview);
            _heroes = new HeroPanel(screen);
            _fight = new FightWindow(screen);
            _objective = Build.Box("panneau-objectif", Build.Text("Votre quête", "discret"), _objectiveName, _objectiveText);
            _journal.AddToClassList("journal");
            _journal.style.display = DisplayStyle.None;
            _recent.pickingMode = PickingMode.Ignore;
            _banner.pickingMode = PickingMode.Ignore;
            _knownDay = screen.View.Day;
            Lay();
            screen.Changed += Show;
            Show();
        }

        private static void Toggle(VisualElement panel)
        {
            panel.style.display = panel.resolvedStyle.display == DisplayStyle.None ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void Lay()
        {
            _root.Clear();
            _root.Add(Build.Box(
                "page",
                Build.Box(
                    "bandeau",
                    Build.Box("bloc-jour", _day, Build.Box("bloc-cycles", _cycles, Build.Box("legende-cycles", Build.Text("Cycles restants", "valeur"), _cyclesOwner))),
                    _time.Root,
                    Build.Box(
                        "menus",
                        CreateMenu("objectif", "Quête", "Affiche ou cache ce que vous devez faire maintenant.", () => Toggle(_objective)),
                        CreateMenu("journal", "Journal", "Tout ce qui s'est passé depuis le début.", () => Toggle(_journal)),
                        CreateMenu("quitter", "Menu", "Revient à l'accueil. La partie est déjà enregistrée.", Leave))),
                Build.Box(
                    "corps",
                    _heroes.Root,
                    Build.Box("plateau", _map.Root, _purse, _recent, _notice, _objective, _journal, _banner),
                    _rust.Root)));
            _root.Add(_fight.Root);
            _root.Add(_dialog);
            _tooltips = new Tooltips(_root);
        }

        private static Button CreateMenu(string id, string text, string explanation, Action press)
        {
            Button button = Build.Button(id, text, press);
            button.AddToClassList("bouton-discret");
            button.tooltip = explanation;
            return button;
        }

        private void Leave()
        {
            _screen.Changed -= Show;
            _tooltips.Detach();
            _leave();
        }

        private void Show()
        {
            _tooltips.Hide();
            GameView view = _screen.View;
            HeroView hero = view.Heroes.First(candidate => candidate.IsSelected);
            _day.text = $"Jour {view.Day}";
            _day.tooltip = "Un jour dure jusqu'à ce que les quatre héros aient terminé leur journée.";
            _cycles.parent.tooltip = "Ce que ce héros peut encore faire aujourd'hui. Un pas ou un round de combat coûte 1 Cycle.";
            _cycles.text = hero.Cycles.ToString();
            _cyclesOwner.text = hero.Name;
            _notice.text = view.Notice;
            _purse.text = $"Bourse : {view.Gold} or";
            _purse.tooltip = "L'or est commun aux quatre héros. Il vient des créatures vaincues et se dépense chez le marchand.";
            _purse.style.display = view.UsesGold ? DisplayStyle.Flex : DisplayStyle.None;
            _time.Show(view);
            _map.Show(view);
            _heroes.Show(view);
            _rust.Show(view);
            _fight.Show(view);
            ShowObjective(view);
            ShowJournal(view);
            ShowDialog(view);
            AnnounceDay(view);
        }

        private void ShowObjective(GameView view)
        {
            _objectiveName.text = view.Objective.Name;
            _objectiveText.text = view.Objective.Text;
            if (view.Objective != _knownObjective)
            {
                _knownObjective = view.Objective;
                _objective.style.display = DisplayStyle.Flex;
            }
        }

        private void AnnounceDay(GameView view)
        {
            if (view.Day == _knownDay)
            {
                return;
            }

            _knownDay = view.Day;
            _banner.text = $"Jour {view.Day}";
            _banner.AddToClassList("annonce-visible");
            _banner.schedule.Execute(() => _banner.RemoveFromClassList("annonce-visible")).ExecuteLater(BannerDuration);
        }

        private void ShowJournal(GameView view)
        {
            _recent.text = string.Join("\n", view.Journal.Skip(Math.Max(0, view.Journal.Count - RecentLines)));
            _journal.Clear();
            _journal.Add(Build.Text("Journal", "sous-titre"));
            foreach (string line in view.Journal.Reverse())
            {
                _journal.Add(Build.Text(line, "ligne-journal"));
            }
        }

        private void ShowDialog(GameView view)
        {
            _dialog.Clear();
            VisualElement window = CreateDialog(view);
            _dialog.style.display = window == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (window != null)
            {
                _dialog.Add(window);
            }
        }

        private static VisualElement CreateStory(StoryView story)
        {
            VisualElement window = Build.Box("fenetre", Build.Text(story.Title, "titre"), Build.Text(story.Text, "texte"));
            if (story.Lesson.Length > 0)
            {
                window.Add(Build.Box("lecon", Build.Text("À savoir", "titre-lecon"), Build.Text(story.Lesson, "texte")));
            }

            return window;
        }

        private VisualElement CreateDialog(GameView view)
        {
            if (view.End != GameEnd.None)
            {
                return Build.Box(
                    "fenetre",
                    Build.Text(view.End == GameEnd.Victory ? "Victoire" : "Défaite", "titre"),
                    Build.Text(view.EndText, "texte"),
                    Build.Text($"Jour {view.Day}, Rouille {view.Rust} sur {view.RustLimit}.", "discret"),
                    Build.Button("retour-menu", "Retour au menu", Leave));
            }

            if (view.Fight != null)
            {
                return null;
            }

            bool hasStory = view.Story != null && view.Commands.Any(command => command.Id == CommandIds.CloseStory);
            if (!hasStory && view.Prompt.Length == 0)
            {
                return null;
            }

            VisualElement window = hasStory
                ? CreateStory(view.Story)
                : Build.Box("fenetre", Build.Text(view.Prompt, "sous-titre"));
            foreach (CommandView command in view.Commands)
            {
                window.Add(Build.Button(command.Id, command.Label, () => _screen.Press(command.Id), command.IsEnabled));
            }

            return window;
        }
    }
}
