using System;
using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core.Tests
{
    public sealed class World
    {
        public const string Player = "joueur-1";
        public const string Lame = "lame";
        public const string Archere = "archere";
        public const string Tisseur = "tisseur";
        public const string Forgeron = "forgeron";

        public const string Rampant = "rampant";
        public const string Sentinelle = "sentinelle";

        public static readonly string[] AllHeroes = { Lame, Archere, Tisseur, Forgeron };

        private readonly Dictionary<string, RegionDefinition> _regions = new Dictionary<string, RegionDefinition>();
        private readonly List<string> _regionOrder = new List<string>();
        private readonly Dictionary<string, int> _costs = new Dictionary<string, int>();
        private readonly List<CreaturePlacement> _creatures = new List<CreaturePlacement>();
        private string _citadel;
        private string _start;

        public static World Line(params string[] regionIds)
        {
            World world = new World().Path(regionIds);
            world._citadel = regionIds[0];
            world._start = regionIds[0];
            return world;
        }

        public World Path(params string[] regionIds)
        {
            foreach (string id in regionIds.Where(id => !_regions.ContainsKey(id)))
            {
                _regions[id] = new RegionDefinition(id, 1, Array.Empty<string>());
                _regionOrder.Add(id);
            }

            for (int i = 1; i < regionIds.Length; i++)
            {
                Link(regionIds[i - 1], regionIds[i]);
                Link(regionIds[i], regionIds[i - 1]);
            }

            return this;
        }

        public World Cost(string regionId, int cost)
        {
            _costs[regionId] = cost;
            return this;
        }

        public World StartingAt(string regionId)
        {
            _start = regionId;
            return this;
        }

        public World Creature(string key, string creatureId, string regionId, bool immobile = false)
        {
            _creatures.Add(new CreaturePlacement(key, creatureId, regionId, immobile));
            return this;
        }

        public GameDefinition Definition()
        {
            return new GameDefinition(
                _regionOrder.Select(id => _regions[id] with { EntryCost = _costs.TryGetValue(id, out int cost) ? cost : 1 }).ToList(),
                Heroes(),
                Creatures(),
                new ChronicleDefinition
                {
                    Id = "test",
                    Version = 1,
                    CitadelId = _citadel,
                    StartRegionId = _start,
                    Creatures = _creatures
                });
        }

        public Game Start(params int[] dice)
        {
            return Game.Create(Definition(), new[] { Player }, new ScriptedDice(dice));
        }

        private static List<HeroDefinition> Heroes()
        {
            return new List<HeroDefinition>
            {
                new HeroDefinition(Lame, HeroRange.Melee, 3, HeroAbility.AbsorbOneDamage),
                new HeroDefinition(Archere, HeroRange.Ranged, 3, HeroAbility.RerollOnes),
                new HeroDefinition(Tisseur, HeroRange.Ranged, 1, HeroAbility.FlipDie),
                new HeroDefinition(Forgeron, HeroRange.Melee, 3, HeroAbility.DiceCountAtLeastThree)
            };
        }

        private static List<CreatureDefinition> Creatures()
        {
            return new List<CreatureDefinition>
            {
                new CreatureDefinition(Rampant, 2, 6, 1, 10, 1, 3),
                new CreatureDefinition(Sentinelle, 2, 8, 5, 16, 2, 5)
            };
        }

        private void Link(string from, string to)
        {
            RegionDefinition region = _regions[from];
            _regions[from] = region with { Neighbors = region.Neighbors.Append(to).ToList() };
        }
    }
}
