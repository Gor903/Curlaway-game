using Curlaway.UI;
using NUnit.Framework;

namespace Curlaway.Tests
{
    public sealed class StyleCardTests
    {
        [TestCase("MinimalLight", "Minimal Light")]
        [TestCase("MinimalDark", "Minimal Dark")]
        [TestCase("Sumie", "Sumie")]
        public void TitleSpacesJoinedWords(string id, string expected) => Assert.AreEqual(expected, StyleCard.Title(id));
    }
}
