using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;
using Veilleurs.Adapters;

namespace Veilleurs.UI
{
    internal sealed class FightWindow
    {
        private const string Thrown = "lance";
        private const int CreatureThrowDelay = 450;
        private const int BlowDelay = 1000;

        private readonly IGameScreen _screen;
        private int _heroesThrownRound;
        private int _creatureThrownRound;

        public FightWindow(IGameScreen screen)
        {
            _screen = screen;
        }

        public VisualElement Root { get; } = Build.Box("combat");

        public void Show(GameView view)
        {
            Root.Clear();
            Root.style.display = view.Fight == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (view.Fight == null)
            {
                _heroesThrownRound = 0;
                _creatureThrownRound = 0;
                return;
            }

            Dictionary<string, CommandView> commands = view.Commands.ToDictionary(command => command.Id);
            Root.Add(Build.Box("combat-fond"));
            Root.Add(Build.Box("combattants", view.Fight.Fighters.Select(fighter => CreateFighter(fighter, view.Fight, commands)).ToArray()));
            Root.Add(CreateScore(view.Fight));
            Root.Add(CreateCreature(view.Fight));
            Root.Add(CreateFooter(view, commands.Values));
            _heroesThrownRound = view.Fight.Fighters.Any(fighter => fighter.Dice.Count > 0) ? view.Fight.Round : 0;
            _creatureThrownRound = view.Fight.CreatureDice.Count > 0 ? view.Fight.Round : 0;
        }

        private VisualElement CreateFighter(FighterView fighter, FightView fight, Dictionary<string, CommandView> commands)
        {
            VisualElement picture = Build.Box("portrait");
            picture.AddToClassList("carte-" + fighter.HeroId);

            VisualElement title = Build.Box(
                "ligne",
                Build.Text(fighter.Name, "nom-combattant"),
                Build.Text($"Force {fighter.Force} · Volonté {fighter.Willpower}", "discret"));
            if (fighter.Loss > 0)
            {
                title.Add(Build.Text($"-{fighter.Loss}", "perte"));
            }

            VisualElement dice = Build.Box("ligne");
            for (int index = 0; index < fighter.Dice.Count; index++)
            {
                dice.Add(CreateHeroDie(fighter, index, fight, commands));
            }

            if (fighter.Dice.Count > 0)
            {
                dice.Add(Build.Text($"+ {fighter.Force} = {fighter.Score}", "total"));
            }

            VisualElement answers = Build.Box("ligne");
            string[] ids =
            {
                CommandIds.Join(fighter.HeroId),
                CommandIds.Decline(fighter.HeroId),
                CommandIds.Continue(fighter.HeroId),
                CommandIds.Leave(fighter.HeroId),
                CommandIds.GivePoint(fighter.HeroId),
                CommandIds.GiveCoin(fighter.HeroId)
            };
            foreach (string id in ids)
            {
                if (commands.Remove(id, out CommandView command))
                {
                    Button answer = CreateCommand(command);
                    answer.tooltip = ExplanationOf(id, fighter.HeroId);
                    answer.EnableInClassList("part-volonte", id == CommandIds.GivePoint(fighter.HeroId));
                    answer.EnableInClassList("part-or", id == CommandIds.GiveCoin(fighter.HeroId));
                    answers.Add(answer);
                }
            }

            if (answers.childCount == 0)
            {
                answers.Add(Build.Text(fighter.Status, "discret"));
            }

            VisualElement lane = Build.Box("combattant", picture, Build.Box("combattant-texte", title, dice, answers));
            lane.AddToClassList("bord-" + fighter.HeroId);
            if (fighter.Loss > 0 && IsNewResult(fight))
            {
                Blow.Strike(lane, "griffes", BlowDelay);
            }

            return lane;
        }

        private bool IsNewResult(FightView fight)
        {
            return fight.CreatureDice.Count > 0 && fight.Round != _creatureThrownRound;
        }

        private VisualElement CreateHeroDie(FighterView fighter, int index, FightView fight, Dictionary<string, CommandView> commands)
        {
            int value = fighter.Dice[index];
            bool canFlip = commands.Remove(CommandIds.Flip(fighter.HeroId, index), out CommandView flip);
            VisualElement die = canFlip ? new Button(() => _screen.Press(flip.Id)) { name = flip.Id, text = value.ToString() } : Build.Text(value.ToString(), "de");
            die.AddToClassList("de");
            die.AddToClassList("de-" + fighter.HeroId);
            die.EnableInClassList("de-a-retourner", canFlip);
            die.EnableInClassList("de-ecarte", !canFlip && fight.CreatureDice.Count > 0 && index != IndexOfBest(fighter.Dice));
            if (canFlip)
            {
                die.Add(Build.Text(flip.Label, "retournement"));
            }

            die.tooltip = canFlip
                ? "Le Tisseur peut retourner ce dé. Touchez-le pour changer sa valeur."
                : "Le meilleur dé du héros s'ajoute à sa force. Les autres ne comptent pas.";
            if (fight.Round != _heroesThrownRound)
            {
                Throw(die, 60 * index);
            }

            return die;
        }

        private VisualElement CreateScore(FightView fight)
        {
            Label heroes = Build.Text(fight.HeroScore > 0 ? fight.HeroScore.ToString() : "–", "score");
            Label creature = Build.Text(fight.CreatureScore > 0 ? fight.CreatureScore.ToString() : "–", "score");
            heroes.AddToClassList("score-heros");
            creature.AddToClassList("score-creature");
            if (fight.CreatureScore > 0 && fight.Round != _creatureThrownRound)
            {
                Throw(creature, CreatureThrowDelay);
            }

            VisualElement scores = Build.Box(
                "scores",
                Build.Text(fight.Round > 0 ? $"Round {fight.Round}" : "Combat", "sous-titre"),
                heroes,
                Build.Text("contre", "discret"),
                creature);
            scores.tooltip = "Les scores des héros s'additionnent. Le camp le plus faible perd la différence en volonté.";
            return scores;
        }

        private VisualElement CreateCreature(FightView fight)
        {
            VisualElement picture = Build.Box("creature-" + fight.CreatureId);
            picture.AddToClassList("adversaire");
            bool isNew = IsNewResult(fight);
            if (fight.CreatureLoss > 0 && isNew)
            {
                Blow.Strike(picture, "lame", BlowDelay);
            }

            picture.schedule.Execute(() => picture.EnableInClassList("vaincu", fight.CreatureWillpower == 0)).ExecuteLater(isNew ? BlowDelay : 0);

            VisualElement fill = Build.Box("volonte-pleine");
            fill.style.width = Length.Percent(100f * fight.CreatureWillpower / fight.CreatureMaximumWillpower);
            VisualElement title = Build.Box(
                "ligne",
                Build.Text(fight.CreatureName, "nom-creature"),
                Build.Text($"Force {fight.CreatureForce} · Volonté {fight.CreatureWillpower} sur {fight.CreatureMaximumWillpower}", "discret"));
            if (fight.CreatureLoss > 0)
            {
                title.Add(Build.Text($"-{fight.CreatureLoss}", "perte"));
            }

            VisualElement dice = Build.Box("ligne");
            for (int index = 0; index < fight.CreatureDice.Count; index++)
            {
                Label die = Build.Text(fight.CreatureDice[index].ToString(), "de");
                die.AddToClassList("de-creature");
                die.tooltip = "Le meilleur dé de la créature s'ajoute à sa force. Ses dés identiques s'additionnent : un double 4 compte pour 8.";
                die.EnableInClassList("de-ecarte", fight.CreatureDice[index] != fight.CreatureCountedValue);
                if (fight.Round != _creatureThrownRound)
                {
                    Throw(die, CreatureThrowDelay + (60 * index));
                }

                dice.Add(die);
            }

            if (fight.CreatureDice.Count > 0)
            {
                dice.Add(Build.Text($"+ {fight.CreatureForce} = {fight.CreatureScore}", "total"));
            }

            return Build.Box("cote-creature", picture, Build.Box("fiche-creature", title, Build.Box("volonte-fond", fill), dice));
        }

        private VisualElement CreateFooter(GameView view, IEnumerable<CommandView> commands)
        {
            VisualElement buttons = Build.Box("ligne", commands.Select(CreateCommand).ToArray());
            return Build.Box(
                "pied-combat",
                Build.Text(view.Fight.Status, "resultat"),
                Build.Text(view.Prompt, "question"),
                Build.Text(view.Notice, "alerte"),
                buttons);
        }

        private Button CreateCommand(CommandView command)
        {
            Button button = Build.Button(command.Id, command.Label, () => _screen.Press(command.Id), command.IsEnabled);
            button.EnableInClassList("bouton-discret", command.Id == CommandIds.ResetShare || command.Id == CommandIds.SpreadWillpower || command.Id == CommandIds.SpreadGold);
            return button;
        }

        private static string ExplanationOf(string commandId, string heroId)
        {
            if (commandId == CommandIds.Join(heroId))
            {
                return "Ce héros se bat. Chaque round lui coûte 1 Cycle, et il risque de perdre de la volonté.";
            }

            if (commandId == CommandIds.Decline(heroId))
            {
                return "Ce héros ne risque rien, mais n'aide pas dans ce combat.";
            }

            if (commandId == CommandIds.Continue(heroId))
            {
                return "Un round de plus, contre 1 Cycle. S'il n'en a plus, il lui en coûte 2 de volonté.";
            }

            if (commandId == CommandIds.GiveCoin(heroId))
            {
                return "Donne 1 or à ce héros. L'or se dépense chez le marchand.";
            }

            return commandId == CommandIds.Leave(heroId)
                ? "Il quitte ce combat pour de bon, sans autre perte. La créature garde ses blessures tant qu'un allié reste."
                : "Donne 1 de volonté à ce héros.";
        }

        private static int IndexOfBest(IReadOnlyList<int> dice)
        {
            return dice.ToList().IndexOf(dice.Max());
        }

        private static void Throw(VisualElement element, int delay)
        {
            element.AddToClassList(Thrown);
            element.schedule.Execute(() => element.RemoveFromClassList(Thrown)).ExecuteLater(50 + delay);
        }
    }
}
