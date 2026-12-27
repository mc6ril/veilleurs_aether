using NUnit.Framework;

namespace Veilleurs.Adapters.Tests
{
    public sealed class FrenchTextTests
    {
        [TestCase(0, "0 Cycle")]
        [TestCase(1, "1 Cycle")]
        [TestCase(2, "2 Cycles")]
        public void A_noun_agrees_with_its_number(int number, string expected)
        {
            Assert.That(FrenchText.Count(number, "Cycle"), Is.EqualTo(expected));
        }

        [TestCase("Le Tisseur", "au Tisseur", "du Tisseur", "le Tisseur")]
        [TestCase("La Lame", "à la Lame", "de la Lame", "la Lame")]
        [TestCase("L'Archère", "à l'Archère", "de l'Archère", "l'Archère")]
        [TestCase("Corniche", "à Corniche", "de Corniche", "Corniche")]
        public void An_article_merges_with_the_sentence(string name, string to, string of, string inside)
        {
            Assert.That((FrenchText.To(name), FrenchText.Of(name), FrenchText.Inside(name)), Is.EqualTo((to, of, inside)));
        }
    }
}
