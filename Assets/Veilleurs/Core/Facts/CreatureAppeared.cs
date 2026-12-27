namespace Veilleurs.Core
{
    public sealed record CreatureAppeared(string CreatureKey, string CreatureId, string RegionId) : Fact;
}
