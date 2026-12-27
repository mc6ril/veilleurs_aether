using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    internal sealed class GameContext
    {
        private readonly Dictionary<string, HeroDefinition> _heroes;
        private readonly Dictionary<string, CreatureDefinition> _creatures;
        private readonly List<Fact> _facts = new List<Fact>();

        public GameContext(GameDefinition definition, GameState state, IDice dice)
        {
            Definition = definition;
            State = state;
            Dice = dice;
            _heroes = definition.Heroes.ToDictionary(hero => hero.Id);
            _creatures = definition.Creatures.ToDictionary(creature => creature.Id);
        }

        public GameDefinition Definition { get; }

        public GameState State { get; }

        public IDice Dice { get; }

        public ChronicleDefinition Chronicle => Definition.Chronicle;

        public bool IsOver => State.Status != GameStatus.InProgress;

        public void Emit(Fact fact)
        {
            _facts.Add(fact);
        }

        public IReadOnlyList<Fact> TakeFacts()
        {
            List<Fact> facts = new List<Fact>(_facts);
            _facts.Clear();
            State.NextFactNumber += facts.Count;
            return facts;
        }

        public HeroState Hero(string heroId)
        {
            return State.Heroes.Single(hero => hero.Id == heroId);
        }

        public HeroDefinition DefinitionOf(HeroState hero)
        {
            return _heroes[hero.Id];
        }

        public CreatureDefinition DefinitionOf(CreatureState creature)
        {
            return _creatures[creature.DefinitionId];
        }

        public CreatureDefinition CreatureDefinition(string definitionId)
        {
            return _creatures[definitionId];
        }

        public CreatureState FindCreature(string key)
        {
            return State.Creatures.Find(creature => creature.Key == key);
        }
    }
}
