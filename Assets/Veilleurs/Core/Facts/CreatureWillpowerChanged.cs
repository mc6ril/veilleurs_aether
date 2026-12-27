namespace Veilleurs.Core
{
    public sealed record CreatureWillpowerChanged(string CreatureKey, int Delta, int Willpower) : Fact;
}
