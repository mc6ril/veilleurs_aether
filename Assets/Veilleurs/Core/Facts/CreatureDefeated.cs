namespace Veilleurs.Core
{
    public sealed record CreatureDefeated(string CreatureKey, string CreatureId, string RegionId) : Fact;
}
