using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    public sealed class GameState
    {
        public int Day { get; set; }

        public int NextFactNumber { get; set; }

        public ulong DiceState { get; set; }

        public List<PlayerState> Players { get; set; } = new List<PlayerState>();

        public List<HeroState> Heroes { get; set; } = new List<HeroState>();

        public List<CreatureState> Creatures { get; set; } = new List<CreatureState>();

        public FightState Fight { get; set; }

        public RewardState Reward { get; set; }

        public GameState Copy()
        {
            GameState copy = (GameState)MemberwiseClone();
            copy.Players = Players.Select(player => player.Copy()).ToList();
            copy.Heroes = Heroes.Select(hero => hero.Copy()).ToList();
            copy.Creatures = Creatures.Select(creature => creature.Copy()).ToList();
            copy.Fight = Fight?.Copy();
            copy.Reward = Reward?.Copy();
            return copy;
        }
    }
}
