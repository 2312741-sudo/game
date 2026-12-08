using NUnit.Framework;
using TramChanh.UI.Menu;
using UnityEngine.UIElements;

namespace TramChanh.Tests.EditMode.UI
{
    public sealed class StoryIntroPanelTests
    {
        [Test]
        public void FirstRun_WalksThroughPagesAndFiresCallbackAtEnd()
        {
            var root = new VisualElement();
            int finishedCount = 0;
            var panel = new StoryIntroPanel(root);

            Assert.That(panel.IsVisible, Is.False);
            panel.Show(0, isFirstRun: true, () => finishedCount++);

            Assert.That(panel.IsVisible, Is.True);
            Assert.That(panel.CurrentPage, Is.EqualTo(0));
            Assert.That(panel.IsFirstRun, Is.True);

            var prev = root.Q<Button>("StoryIntroPrev");
            var skip = root.Q<Button>("StoryIntroSkip");
            var next = root.Q<Button>("StoryIntroNext");
            Assert.That(prev.enabledSelf, Is.False);
            Assert.That(skip.text, Is.EqualTo("Bỏ qua"));
            Assert.That(next.text, Is.EqualTo("Tiếp theo →"));

            panel.PrevPage();
            Assert.That(panel.CurrentPage, Is.EqualTo(0));

            for (int i = 0; i < panel.PageCount - 1; i++)
            {
                panel.NextPage();
            }

            Assert.That(panel.IsVisible, Is.True);
            Assert.That(panel.CurrentPage, Is.EqualTo(panel.PageCount - 1));
            Assert.That(prev.enabledSelf, Is.True);
            Assert.That(next.text, Is.EqualTo("Bắt đầu bán hàng!"));
            Assert.That(finishedCount, Is.EqualTo(0));

            panel.NextPage();
            Assert.That(panel.IsVisible, Is.False);
            Assert.That(finishedCount, Is.EqualTo(1));
        }

        [Test]
        public void ReplayMode_ShowsCloseLabelsAndCanPageBackward()
        {
            var root = new VisualElement();
            int closedCount = 0;
            var panel = new StoryIntroPanel(root);

            panel.Show(2, isFirstRun: false, () => closedCount++);
            Assert.That(panel.CurrentPage, Is.EqualTo(2));
            Assert.That(root.Q<Button>("StoryIntroSkip").text, Is.EqualTo("Đóng"));

            panel.PrevPage();
            Assert.That(panel.CurrentPage, Is.EqualTo(1));

            panel.Show(panel.PageCount - 1, isFirstRun: false);
            Assert.That(root.Q<Button>("StoryIntroNext").text, Is.EqualTo("Quay lại quầy"));

            panel.Close();
            Assert.That(panel.IsVisible, Is.False);
            Assert.That(closedCount, Is.EqualTo(1));
            panel.Close();
            Assert.That(closedCount, Is.EqualTo(1));
        }
    }
}
