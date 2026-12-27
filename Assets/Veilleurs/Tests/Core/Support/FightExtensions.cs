namespace Veilleurs.Core.Tests
{
    public static class FightExtensions
    {
        public static ActionResult Attack(this Game game, string heroId, string creatureKey = "cible")
        {
            return game.Do(new StartFight(World.Player, heroId, creatureKey));
        }

        public static ActionResult Join(this Game game, string heroId)
        {
            return game.Do(new JoinFight(World.Player, heroId));
        }

        public static ActionResult Decline(this Game game, string heroId)
        {
            return game.Do(new DeclineFight(World.Player, heroId));
        }

        public static ActionResult Continue(this Game game, string heroId)
        {
            return game.Do(new ContinueFight(World.Player, heroId));
        }

        public static ActionResult Leave(this Game game, string heroId)
        {
            return game.Do(new LeaveFight(World.Player, heroId));
        }
    }
}
