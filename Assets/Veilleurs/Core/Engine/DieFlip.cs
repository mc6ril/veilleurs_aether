namespace Veilleurs.Core
{
    public static class DieFlip
    {
        private const int Sides = 6;

        public static int Opposite(int value)
        {
            return Sides + 1 - value;
        }

        public static bool IsAllowed(int value)
        {
            return value < Opposite(value);
        }
    }
}
