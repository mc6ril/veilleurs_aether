using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    public sealed class GameDataReader
    {
        private readonly string _folder;

        public GameDataReader(string folder)
        {
            _folder = folder;
        }

        public GameData Read(string chronicleId)
        {
            MapFile map = ReadFile<MapFile>(Path.Combine(chronicleId, "carte.json"));
            GameDefinition definition = new GameDefinition(
                map.Regions.Select(region => new RegionDefinition(region.Id, region.EntryCost, NeighborsOf(region.Id, map.Links))).ToList(),
                ReadFile<List<HeroDefinition>>("heros.json"),
                ReadFile<List<CreatureDefinition>>(Path.Combine(chronicleId, "creatures.json")),
                ReadFile<ChronicleDefinition>(Path.Combine(chronicleId, "chronique.json")));
            return new GameData(
                definition,
                map.Regions.Select(region => new RegionLayout(region.Id, region.X, region.Y, region.IsPlace)).ToList(),
                ReadFile<GameTexts>(Path.Combine(chronicleId, "textes.json")));
        }

        private static List<string> NeighborsOf(string regionId, IEnumerable<IReadOnlyList<string>> links)
        {
            return links.Where(link => link.Contains(regionId)).Select(link => link.First(id => id != regionId)).ToList();
        }

        private TContent ReadFile<TContent>(string name)
        {
            string path = Path.Combine(_folder, name);
            try
            {
                return JsonConvert.DeserializeObject<TContent>(File.ReadAllText(path), GameJson.Settings);
            }
            catch (Exception error) when (error is JsonException || error is IOException)
            {
                throw new GameDataException(path, error);
            }
        }
    }
}
