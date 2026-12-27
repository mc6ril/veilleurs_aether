namespace Veilleurs.Core
{
    public sealed record DrinkWell(string PlayerId, string HeroId) : GameAction(PlayerId, HeroId);
}
