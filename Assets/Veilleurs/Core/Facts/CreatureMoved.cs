namespace Veilleurs.Core
{
    public sealed record CreatureMoved(string CreatureKey, string FromRegionId, string ToRegionId) : Fact;
}
