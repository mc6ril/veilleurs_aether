namespace Veilleurs.Core
{
    public sealed record CreatureForceChanged(string CreatureKey, int Delta, int Force) : Fact;
}
