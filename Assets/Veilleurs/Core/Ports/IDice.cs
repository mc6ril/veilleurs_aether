namespace Veilleurs.Core
{
    public interface IDice
    {
        ulong State { get; }

        int Roll(int sides);
    }
}
