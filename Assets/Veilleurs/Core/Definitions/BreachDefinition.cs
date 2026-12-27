namespace Veilleurs.Core
{
    public sealed record BreachDefinition(string RegionId, string CreatureId, int ClosingCost)
    {
        private string KeyPrefix => "breche:" + RegionId + ":";

        public string CreatureKey(int day)
        {
            return KeyPrefix + day;
        }

        public bool IsOriginOf(string creatureKey)
        {
            return creatureKey.StartsWith(KeyPrefix, System.StringComparison.Ordinal);
        }
    }
}
