using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;
using Veilleurs.Adapters;

namespace Veilleurs.UI
{
    internal sealed class HeroPanel
    {
        private const float MaximumWillpower = 20;

        private readonly IGameScreen _screen;
        private GameView _view;
        private string _openItemId;

        public HeroPanel(IGameScreen screen)
        {
            _screen = screen;
        }

        public VisualElement Root { get; } = Build.Box("colonne-heros");

        public void Show(GameView view)
        {
            _view = view;
            Root.Clear();
            foreach (HeroView hero in view.Heroes)
            {
                Root.Add(CreateCard(hero));
            }

            VisualElement actions = Build.Box("actions-heros");
            foreach (CommandView command in view.Commands.Where(IsAction).OrderBy(command => command.Id == CommandIds.EndDay))
            {
                Button button = Build.Button("action-" + command.Id, command.Label, () => _screen.Press(command.Id), command.IsEnabled);
                button.EnableInClassList("bouton-discret", command.Id != CommandIds.EndDay);
                button.tooltip = ExplanationOf(command.Id);
                actions.Add(button);
            }

            Root.Add(actions);
        }

        private static bool IsAction(CommandView command)
        {
            return command.Id == CommandIds.UndoMove
                || command.Id == CommandIds.EndDay
                || command.Id == CommandIds.Drink
                || command.Id == CommandIds.CloseBreach
                || command.Id.StartsWith(CommandIds.Buy(string.Empty));
        }

        private static string ExplanationOf(string commandId)
        {
            switch (commandId)
            {
                case CommandIds.UndoMove:
                    return "Le héros revient où il était et récupère ses Cycles. Impossible si le trajet a révélé quelque chose.";
                case CommandIds.EndDay:
                    return "Ce héros ne fera plus rien avant l'aube. La nuit tombe quand les quatre ont terminé.";
                case CommandIds.Drink:
                    return "Rend de la volonté à ce héros, sans dépenser de Cycle. Un seul héros par jour et par puits.";
                case CommandIds.CloseBreach:
                    return "Plus rien n'en sortira. Impossible tant qu'une créature est dans la région.";
                default:
                    return "Payé par la bourse commune. Seul le héros choisi en profite. Aucun Cycle dépensé.";
            }
        }

        private VisualElement CreateCard(HeroView hero)
        {
            VisualElement picture = Build.Box("portrait");
            picture.AddToClassList("carte-" + hero.Id);
            VisualElement text = Build.Box(
                "fiche-texte",
                Build.Text(hero.Name, "nom-heros"),
                CreateWillpower(hero),
                Build.Box("ligne", CreateForce(hero), CreateDice(hero)),
                CreateItems(hero));
            if (hero.DayEnded)
            {
                text.Add(Build.Text("Journée terminée", "discret"));
            }

            Button card = new Button(() => Select(hero.Id)) { name = "heros-" + hero.Id };
            card.AddToClassList("fiche");
            card.AddToClassList("bord-" + hero.Id);
            card.EnableInClassList("choisi", hero.IsSelected);
            card.EnableInClassList("termine", hero.DayEnded);
            card.Add(Build.Box("fiche-ligne", picture, text));
            if (hero.IsSelected)
            {
                card.Add(Build.Text(hero.Ability, "capacite"));
                card.Add(CreateItemActions(hero));
            }

            return card;
        }

        private VisualElement CreateWillpower(HeroView hero)
        {
            VisualElement fill = Build.Box("volonte-pleine");
            fill.AddToClassList("volonte-heros");
            fill.style.width = Length.Percent(100f * hero.Willpower / MaximumWillpower);
            fill.EnableInClassList("volonte-basse", hero.Willpower < _view.FullDiceWillpower);
            VisualElement threshold = Build.Box("seuil");
            threshold.style.left = Length.Percent(100f * _view.FullDiceWillpower / MaximumWillpower);
            VisualElement line = Build.Box("volonte-ligne", Build.Text($"Volonté {hero.Willpower}", "valeur"), Build.Box("volonte-fond", fill, threshold));
            line.tooltip = $"La vie du héros, jusqu'à {MaximumWillpower}. Sous le trait ({_view.FullDiceWillpower}), il lance un dé de moins. À 0, il s'effondre et sort du combat affaibli.";
            return line;
        }

        private static Label CreateForce(HeroView hero)
        {
            Label force = Build.Text($"Force {hero.Force}", "valeur");
            force.tooltip = "En combat, la force s'ajoute au meilleur dé du héros.";
            return force;
        }

        private static VisualElement CreateDice(HeroView hero)
        {
            VisualElement dice = Build.Box("ligne");
            dice.tooltip = $"{FrenchText.Count(hero.Dice, "dé")} en combat. Seul le meilleur compte.";
            for (int count = 0; count < hero.Dice; count++)
            {
                VisualElement die = Build.Box("petit-de");
                die.AddToClassList("de-" + hero.Id);
                dice.Add(die);
            }

            return dice;
        }

        private VisualElement CreateItems(HeroView hero)
        {
            VisualElement items = Build.Box("sac");
            foreach (ItemView item in hero.Items)
            {
                Button chip = new Button(() => Open(hero, item.Id)) { name = "objet-" + item.Id, text = item.Name, tooltip = "Touchez cet objet pour le donner à un héros de la même région ou le déposer." };
                chip.AddToClassList("objet-porte");
                chip.EnableInClassList("objet-ouvert", hero.IsSelected && item.Id == _openItemId);
                items.Add(chip);
            }

            return items;
        }

        private VisualElement CreateItemActions(HeroView hero)
        {
            VisualElement actions = Build.Box("actions-objet");
            if (_openItemId == null || hero.Items.All(item => item.Id != _openItemId))
            {
                return actions;
            }

            IEnumerable<string> ids = _view.Heroes.Select(other => CommandIds.Give(_openItemId, other.Id)).Append(CommandIds.Drop(_openItemId));
            foreach (CommandView command in _view.Commands.Where(command => ids.Contains(command.Id)))
            {
                Button button = Build.Button(command.Id, command.Label, () => _screen.Press(command.Id), command.IsEnabled);
                button.AddToClassList("bouton-discret");
                actions.Add(button);
            }

            return actions;
        }

        private void Select(string heroId)
        {
            _openItemId = null;
            _screen.SelectHero(heroId);
        }

        private void Open(HeroView hero, string itemId)
        {
            _openItemId = hero.IsSelected && _openItemId == itemId ? null : itemId;
            _screen.SelectHero(hero.Id);
        }
    }
}
