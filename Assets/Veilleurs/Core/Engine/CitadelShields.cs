using System;

namespace Veilleurs.Core
{
    public static class CitadelShields
    {
        private const int HeroesAndShields = 5;

        public static int For(int heroCount)
        {
            return Math.Max(1, HeroesAndShields - heroCount);
        }
    }
}
