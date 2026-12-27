namespace Veilleurs.Adapters
{
    public static class FrenchText
    {
        public static string Count(int number, string noun)
        {
            return number > 1 ? $"{number} {noun}s" : $"{number} {noun}";
        }

        public static string Inside(string name)
        {
            return StartsWithArticle(name) ? char.ToLowerInvariant(name[0]) + name.Substring(1) : name;
        }

        public static string To(string name)
        {
            return name.StartsWith("Le ") ? "au " + name.Substring(3) : "à " + Inside(name);
        }

        public static string Of(string name)
        {
            return name.StartsWith("Le ") ? "du " + name.Substring(3) : "de " + Inside(name);
        }

        private static bool StartsWithArticle(string name)
        {
            return name.StartsWith("Le ") || name.StartsWith("La ") || name.StartsWith("L'");
        }
    }
}
