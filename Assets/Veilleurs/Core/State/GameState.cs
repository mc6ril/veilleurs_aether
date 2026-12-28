using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    public sealed class GameState
    {
        public string ChronicleId { get; set; }

        public int ChronicleVersion { get; set; }

        public GameStatus Status { get; set; }

        public int Rust { get; set; }

        public int Shields { get; set; }

        public string ObjectiveId { get; set; }

        public int Day { get; set; }

        public int NextFactNumber { get; set; }

        public ulong DiceState { get; set; }

        public List<PlayerState> Players { get; set; } = new List<PlayerState>();

        public List<HeroState> Heroes { get; set; } = new List<HeroState>();

        public List<CreatureState> Creatures { get; set; } = new List<CreatureState>();

        public List<ItemState> Items { get; set; } = new List<ItemState>();

        public List<string> Fogs { get; set; } = new List<string>();

        public List<string> DriedWells { get; set; } = new List<string>();

        public List<string> OpenBreaches { get; set; } = new List<string>();

        public string RumblingBreach { get; set; }

        public List<string> TriggeredEvents { get; set; } = new List<string>();

        public List<HeroState> UndoableMoves { get; set; } = new List<HeroState>();

        public FightState Fight { get; set; }

        public RewardState Reward { get; set; }

        public GameState Copy()
        {
            GameState copy = (GameState)MemberwiseClone();
            copy.Players = Players.Select(player => player.Copy()).ToList();
            copy.Heroes = Heroes.Select(hero => hero.Copy()).ToList();
            copy.Creatures = Creatures.Select(creature => creature.Copy()).ToList();
            copy.Items = Items.Select(item => item.Copy()).ToList();
            copy.Fogs = new List<string>(Fogs);
            copy.DriedWells = new List<string>(DriedWells);
            copy.OpenBreaches = new List<string>(OpenBreaches);
            copy.TriggeredEvents = new List<string>(TriggeredEvents);
            copy.UndoableMoves = UndoableMoves.Select(hero => hero.Copy()).ToList();
            copy.Fight = Fight?.Copy();
            copy.Reward = Reward?.Copy();
            return copy;
        }
    }
}
