using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public static class GameExtensions
    {
        public static HeroState Hero(this Game game, string heroId)
        {
            return game.Snapshot().Heroes.Single(hero => hero.Id == heroId);
        }

        public static ActionResult Do(this Game game, GameAction action)
        {
            ActionResult result = game.Execute(action);
            Assert.That(result.Refusal, Is.EqualTo(Refusal.None));
            return result;
        }

        public static ActionResult Move(this Game game, string heroId, string regionId)
        {
            return game.Do(new MoveHero(World.Player, heroId, regionId));
        }

        public static void EndDays(this Game game, params string[] heroIds)
        {
            foreach (string heroId in heroIds)
            {
                game.Do(new EndDay(World.Player, heroId));
            }
        }

        public static void AssertRefused(this Game game, GameAction action, Refusal refusal)
        {
            GameState before = game.Snapshot();
            ActionResult result = game.Execute(action);
            Assert.That(result.Refusal, Is.EqualTo(refusal));
            Assert.That(result.Facts, Is.Empty);
            Assert.That(game.Snapshot().NextFactNumber, Is.EqualTo(before.NextFactNumber));
        }

        public static T Single<T>(this ActionResult result) where T : Fact
        {
            return result.Facts.OfType<T>().Single();
        }
    }
}
