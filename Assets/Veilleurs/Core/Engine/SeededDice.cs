namespace Veilleurs.Core
{
    public sealed class SeededDice : IDice
    {
        public SeededDice(ulong state)
        {
            State = state;
        }

        public ulong State { get; private set; }

        public int Roll(int sides)
        {
            State += 0x9E3779B97F4A7C15UL;
            ulong mixed = State;
            mixed = (mixed ^ (mixed >> 30)) * 0xBF58476D1CE4E5B9UL;
            mixed = (mixed ^ (mixed >> 27)) * 0x94D049BB133111EBUL;
            mixed ^= mixed >> 31;
            return (int)(mixed % (ulong)sides) + 1;
        }
    }
}
