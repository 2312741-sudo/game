using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace TramChanh.UI.Menu
{
    /// <summary>
    /// Full-screen paginated storybook and starting gameplay guide rendered with UI Toolkit.
    /// Styled with <see cref="UiStyle"/> (deep tea green, brand orange, lime gold).
    /// </summary>
    public sealed class StoryIntroPanel
    {
        private static readonly Color BackdropColor = new Color(0.02f, 0.05f, 0.04f, 0.86f);
        private static readonly Color HighlightBg = new Color(0.04f, 0.10f, 0.07f, 0.90f);
        private static readonly Color DotActive = UiStyle.Orange;
        private static readonly Color DotVisited = new Color(0.30f, 0.80f, 0.45f, 0.85f);
        private static readonly Color DotUpcoming = new Color(1f, 1f, 1f, 0.18f);

        private readonly IReadOnlyList<StoryPage> _pages;
        private readonly VisualElement _panel;
        private readonly Label _badge;
        private readonly Label _pageCounter;
        private readonly VisualElement _iconHost;
        private readonly Label _title;
        private readonly Label _subtitle;
        private readonly VisualElement _dotsRow;
        private readonly ScrollView _scroll;
        private readonly Label _body;
        private readonly VisualElement _highlightBox;
        private readonly Label _highlight;
        private readonly Button _prevButton;
        private readonly Button _skipButton;
        private readonly Button _nextButton;
        private Action _onFinished;
        private int _currentPage;
        private bool _isFirstRun;

        public StoryIntroPanel(VisualElement root, IReadOnlyList<StoryPage> pages = null, Action onFinished = null)
        {
            if (root == null) { throw new ArgumentNullException(nameof(root)); }
            _pages = pages != null && pages.Count > 0 ? pages : StoryBook.Pages;
            _onFinished = onFinished;

            _panel = new VisualElement { name = "StoryIntroPanel" };
            _panel.style.position = Position.Absolute;
            _panel.style.left = 0f;
            _panel.style.right = 0f;
            _panel.style.top = 0f;
            _panel.style.bottom = 0f;
            _panel.style.backgroundColor = UiStyle.BackdropDark;
            _panel.style.alignItems = Align.Center;
            _panel.style.justifyContent = Justify.Center;
            _panel.style.display = DisplayStyle.None;

            var card = new VisualElement();
            card.style.width = 720f;
            card.style.maxWidth = Length.Percent(92f);
            card.style.maxHeight = Length.Percent(88f);
            UiStyle.MakeModalCard(card, 26f, 32f);
            _panel.Add(card);

            var topBar = new VisualElement();
            topBar.style.flexDirection = FlexDirection.Row;
            topBar.style.justifyContent = Justify.SpaceBetween;
            topBar.style.alignItems = Align.Center;
            topBar.style.marginBottom = 10f;

            _badge = new Label();
            _badge.style.fontSize = 12f;
            _badge.style.unityFontStyleAndWeight = FontStyle.Bold;
            _badge.style.color = Color.white;
            _badge.style.backgroundColor = UiStyle.Orange;
            _badge.style.paddingTop = 4f;
            _badge.style.paddingBottom = 4f;
            _badge.style.paddingLeft = 10f;
            _badge.style.paddingRight = 10f;
            UiStyle.Round(_badge, 7f);
            topBar.Add(_badge);

            _pageCounter = new Label();
            _pageCounter.style.fontSize = 13f;
            _pageCounter.style.color = UiStyle.Dim;
            topBar.Add(_pageCounter);
            card.Add(topBar);

            var headerRow = new VisualElement();
            headerRow.style.flexDirection = FlexDirection.Row;
            headerRow.style.alignItems = Align.Center;
            headerRow.style.marginBottom = 10f;

            _iconHost = new VisualElement();
            _iconHost.style.marginRight = 12f;
            headerRow.Add(_iconHost);

            var titleCol = new VisualElement();
            titleCol.style.flexGrow = 1f;
            titleCol.style.flexShrink = 1f;

            _title = new Label();
            _title.style.fontSize = 24f;
            _title.style.unityFontStyleAndWeight = FontStyle.Bold;
            _title.style.color = UiStyle.Gold;
            _title.style.whiteSpace = WhiteSpace.Normal;
            titleCol.Add(_title);

            _subtitle = new Label();
            _subtitle.style.fontSize = 14f;
            _subtitle.style.color = UiStyle.Dim;
            _subtitle.style.whiteSpace = WhiteSpace.Normal;
            _subtitle.style.marginTop = 2f;
            titleCol.Add(_subtitle);

            headerRow.Add(titleCol);
            card.Add(headerRow);

            _dotsRow = new VisualElement();
            _dotsRow.style.flexDirection = FlexDirection.Row;
            _dotsRow.style.justifyContent = Justify.Center;
            _dotsRow.style.alignItems = Align.Center;
            _dotsRow.style.marginBottom = 12f;
            card.Add(_dotsRow);

            _scroll = new ScrollView(ScrollViewMode.Vertical);
            _scroll.style.maxHeight = 330f;
            _scroll.style.marginBottom = 14f;
            _scroll.style.paddingRight = 6f;

            _body = new Label();
            _body.style.fontSize = 15.5f;
            _body.style.color = UiStyle.Cream;
            _body.style.whiteSpace = WhiteSpace.Normal;
            _body.style.marginBottom = 12f;
            _scroll.Add(_body);

            _highlightBox = new VisualElement();
            _highlightBox.style.backgroundColor = HighlightBg;
            _highlightBox.style.paddingTop = 10f;
            _highlightBox.style.paddingBottom = 10f;
            _highlightBox.style.paddingLeft = 14f;
            _highlightBox.style.paddingRight = 14f;
            _highlightBox.style.borderLeftWidth = 4f;
            _highlightBox.style.borderLeftColor = UiStyle.Gold;
            UiStyle.Round(_highlightBox, 10f);

            _highlight = new Label();
            _highlight.style.fontSize = 14f;
            _highlight.style.color = UiStyle.Gold;
            _highlight.style.whiteSpace = WhiteSpace.Normal;
            _highlightBox.Add(_highlight);
            _scroll.Add(_highlightBox);

            card.Add(_scroll);

            var footer = new VisualElement();
            footer.style.flexDirection = FlexDirection.Row;
            footer.style.justifyContent = Justify.SpaceBetween;
            footer.style.alignItems = Align.Center;
            footer.style.marginTop = 4f;

            _prevButton = new Button(PrevPage) { name = "StoryIntroPrev", text = "← Quay lại" };
            UiStyle.StyleButton(_prevButton, false);
            _prevButton.style.minWidth = 130f;

            _skipButton = new Button(Close) { name = "StoryIntroSkip", text = "Bỏ qua" };
            UiStyle.StyleButton(_skipButton, false);
            _skipButton.style.minWidth = 110f;

            _nextButton = new Button(NextPage) { name = "StoryIntroNext", text = "Tiếp theo →" };
            UiStyle.StyleButton(_nextButton, true);
            _nextButton.style.minWidth = 170f;

            footer.Add(_prevButton);
            footer.Add(_skipButton);
            footer.Add(_nextButton);
            card.Add(footer);

            var keyHint = new Label("Phím tắt: ← / → lật trang  ·  Enter: tiếp  ·  Esc: đóng");
            keyHint.style.fontSize = 12f;
            keyHint.style.color = new Color(0.75f, 0.85f, 0.78f, 0.72f);
            keyHint.style.unityTextAlign = TextAnchor.MiddleCenter;
            keyHint.style.marginTop = 10f;
            card.Add(keyHint);

            root.Add(_panel);
        }

        public bool IsVisible => _panel.style.display.value == DisplayStyle.Flex;
        public int CurrentPage => _currentPage;
        public int PageCount => _pages.Count;
        public bool IsFirstRun => _isFirstRun;

        public void Show(int startPage = 0, bool isFirstRun = false, Action onFinished = null)
        {
            if (onFinished != null) { _onFinished = onFinished; }
            _isFirstRun = isFirstRun;
            _currentPage = Mathf.Clamp(startPage, 0, _pages.Count - 1);
            RenderPage();
            _panel.style.display = DisplayStyle.Flex;
            _panel.BringToFront();
        }

        public void Hide()
        {
            _panel.style.display = DisplayStyle.None;
        }

        public void NextPage()
        {
            if (_currentPage + 1 < _pages.Count)
            {
                _currentPage++;
                RenderPage();
                return;
            }
            Close();
        }

        public void PrevPage()
        {
            if (_currentPage <= 0) { return; }
            _currentPage--;
            RenderPage();
        }

        public void Close()
        {
            if (!IsVisible) { return; }
            Hide();
            Action callback = _onFinished;
            _onFinished = null;
            callback?.Invoke();
        }

        private void RenderPage()
        {
            StoryPage page = _pages[_currentPage];
            _badge.text = page.Badge;
            _pageCounter.text = "Trang " + (_currentPage + 1) + " / " + _pages.Count;
            _title.text = page.Title;
            _subtitle.text = page.Subtitle;
            _subtitle.style.display = string.IsNullOrEmpty(page.Subtitle) ? DisplayStyle.None : DisplayStyle.Flex;
            _body.text = page.Body;

            bool hasHighlight = !string.IsNullOrEmpty(page.Highlight);
            _highlight.text = page.Highlight;
            _highlightBox.style.display = hasHighlight ? DisplayStyle.Flex : DisplayStyle.None;

            _iconHost.Clear();
            if (!string.IsNullOrEmpty(page.IconName))
            {
                Image icon = UiIcons.Make(page.IconName, 40f);
                if (icon.style.display.value != DisplayStyle.None)
                {
                    _iconHost.Add(icon);
                    _iconHost.style.display = DisplayStyle.Flex;
                }
                else
                {
                    _iconHost.style.display = DisplayStyle.None;
                }
            }
            else
            {
                _iconHost.style.display = DisplayStyle.None;
            }

            _dotsRow.Clear();
            for (int i = 0; i < _pages.Count; i++)
            {
                var dot = new VisualElement();
                dot.style.width = i == _currentPage ? 26f : 10f;
                dot.style.height = 7f;
                dot.style.marginLeft = 4f;
                dot.style.marginRight = 4f;
                dot.style.backgroundColor = i == _currentPage ? DotActive : (i < _currentPage ? DotVisited : DotUpcoming);
                UiStyle.Round(dot, 4f);
                _dotsRow.Add(dot);
            }

            bool isFirstPage = _currentPage == 0;
            bool isLastPage = _currentPage == _pages.Count - 1;
            _prevButton.SetEnabled(!isFirstPage);
            _prevButton.style.opacity = isFirstPage ? 0.35f : 1f;
            _skipButton.text = _isFirstRun ? "Bỏ qua" : "Đóng";
            _nextButton.text = isLastPage
                ? (_isFirstRun ? "Bắt đầu bán hàng!" : "Quay lại quầy")
                : "Tiếp theo →";

            if (_scroll.verticalScroller != null) { _scroll.scrollOffset = Vector2.zero; }
        }
    }
}
