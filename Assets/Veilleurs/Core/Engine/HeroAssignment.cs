using System;
using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    internal static class HeroAssignment
    {
        private const int MaximumPlayers = 4;

        public static List<PlayerState> Share(IReadOnlyList<string> playerIds, IReadOnlyList<string> heroIds)
        {
            if (playerIds.Count == 0 || playerIds.Count > MaximumPlayers || playerIds.Distinct().Count() != playerIds.Count)
            {
                throw new ArgumentException("De 1 à 4 joueurs différents.", nameof(playerIds));
            }

            int next = 0;
            return playerIds.Select((playerId, index) =>
            {
                int count = (heroIds.Count / playerIds.Count) + (index < heroIds.Count % playerIds.Count ? 1 : 0);
                PlayerState player = new PlayerState { Id = playerId, HeroIds = heroIds.Skip(next).Take(count).ToList() };
                next += count;
                return player;
            }).ToList();
        }
    }
}
