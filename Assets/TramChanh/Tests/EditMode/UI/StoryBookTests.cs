using NUnit.Framework;
using TramChanh.Save;
using TramChanh.UI.Menu;

namespace TramChanh.Tests.EditMode.UI
{
    public sealed class StoryBookTests
    {
        [Test]
        public void DefaultPages_AreNonEmptyAndReferenceValidIcons()
        {
            Assert.That(StoryBook.Pages.Count, Is.EqualTo(5));
            for (int i = 0; i < StoryBook.Pages.Count; i++)
            {
                StoryPage page = StoryBook.Pages[i];
                Assert.That(page.Badge, Is.Not.Null.And.Not.Empty, "page " + i + " badge");
                Assert.That(page.Title, Is.Not.Null.And.Not.Empty, "page " + i + " title");
                Assert.That(page.Body, Is.Not.Null.And.Not.Empty, "page " + i + " body");
                if (!string.IsNullOrEmpty(page.IconName))
                {
                    Assert.That(UiIcons.Load(page.IconName), Is.Not.Null, "missing icon " + page.IconName);
                }
            }
        }

        [Test]
        public void SeenFlag_RoundTripsInSettingsStore()
        {
            var store = new DictionarySettingsStore();
            Assert.That(StoryBook.HasSeenIntro(null), Is.False);
            Assert.That(StoryBook.HasSeenIntro(store), Is.False);
            StoryBook.MarkIntroSeen(null);
            StoryBook.MarkIntroSeen(store);
            Assert.That(StoryBook.HasSeenIntro(store), Is.True);
        }
    }
}
