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
                CommandIds.GivePoint(fighter.HeroId)
            };
            foreach (string id in ids)
            {
                if (commands.Remove(id, out CommandView command))
                {
                    answers.Add(CreateCommand(command));
                }
            }

            if (answers.childCount == 0)
            {
                answers.Add(Build.Text(fighter.Status, "discret"));
            }

            VisualElement lane = Build.Box("combattant", picture, Build.Box("combattant-texte", title, dice, answers));
            lane.AddToClassList("bord-" + fighter.HeroId);
            return lane;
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

            return Build.Box(
                "scores",
                Build.Text(fight.Round > 0 ? $"Round {fight.Round}" : "Combat", "sous-titre"),
                heroes,
                Build.Text("contre", "discret"),
                creature);
        }

        private VisualElement CreateCreature(FightView fight)
        {
            VisualElement picture = Build.Box("creature-" + fight.CreatureId);
            picture.AddToClassList("adversaire");
            picture.EnableInClassList("vaincu", fight.CreatureWillpower == 0);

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
                die.EnableInClassList("de-ecarte", index != IndexOfBest(fight.CreatureDice));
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
            button.EnableInClassList("bouton-discret", command.Id == CommandIds.ResetShare);
            return button;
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
