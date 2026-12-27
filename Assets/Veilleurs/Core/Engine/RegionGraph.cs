using System;
using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    internal sealed class RegionGraph
    {
        private readonly Dictionary<string, RegionDefinition> _regions;
        private readonly List<string> _order;

        public RegionGraph(IEnumerable<RegionDefinition> regions)
        {
            _regions = regions.ToDictionary(region => region.Id);
            _order = _regions.Keys.ToList();
        }

        public bool Contains(string regionId)
        {
            return regionId != null && _regions.ContainsKey(regionId);
        }

        public int EntryCost(string regionId)
        {
            return _regions[regionId].EntryCost;
        }

        public bool AreNeighbors(string first, string second)
        {
            return _regions[first].Neighbors.Contains(second);
        }

        public IReadOnlyList<string> CheapestPath(string from, string to)
        {
            return Path(from, to, EntryCost);
        }

        public IReadOnlyList<string> ShortestPath(string from, string to)
        {
            return Path(from, to, _ => 1);
        }

        private IReadOnlyList<string> Path(string from, string to, Func<string, int> costOf)
        {
            Dictionary<string, int> distances = new Dictionary<string, int> { [from] = 0 };
            Dictionary<string, string> previous = new Dictionary<string, string>();
            HashSet<string> visited = new HashSet<string>();

            while (true)
            {
                string current = _order.Where(id => distances.ContainsKey(id) && !visited.Contains(id))
                    .OrderBy(id => distances[id]).FirstOrDefault();
                if (current == null || current == to)
                {
                    break;
                }

                visited.Add(current);
                foreach (string neighbor in _regions[current].Neighbors)
                {
                    int distance = distances[current] + costOf(neighbor);
                    if (!distances.TryGetValue(neighbor, out int known) || distance < known)
                    {
                        distances[neighbor] = distance;
                        previous[neighbor] = current;
                    }
                }
            }

            List<string> path = new List<string>();
            for (string step = to; step != from && previous.ContainsKey(step); step = previous[step])
            {
                path.Insert(0, step);
            }

            return path;
        }
    }
}
