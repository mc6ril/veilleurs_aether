namespace Veilleurs.Core
{
    public sealed class CreatureState
    {
        public string Key { get; set; }

        public string DefinitionId { get; set; }

        public string RegionId { get; set; }

        public int Willpower { get; set; }

        public int ForceLost { get; set; }

        public bool Immobile { get; set; }

        public CreatureState Copy()
        {
            return (CreatureState)MemberwiseClone();
        }
    }
}
