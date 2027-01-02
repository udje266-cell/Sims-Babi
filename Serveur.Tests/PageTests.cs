using NUnit.Framework;

namespace SimsBabi.Server.Tests
{
    public class PageTests
    {
        [Test]
        public void PageNote_StaysOnOneShortLine_WithoutAddress()
        {
            Assert.That(WebPage.Clean("arrêt, 0.7.1, Android\nVoix : faux https://babisims.exemple/Build/a.js:18"), Is.EqualTo("arrêt, 0.7.1, Android Voix : faux"));
            Assert.That(WebPage.Clean(new string('a', 5000)).Length, Is.LessThanOrEqualTo(320));
            Assert.That(WebPage.Clean("  \n "), Is.Empty);
        }
    }
}
