using System;
using TramChanh.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TramChanh.UI.Menu
{
    /// <summary>End-of-day card: orders served and failed, with a Continue button. Pure view; the owner pauses and resumes the game.</summary>
    public sealed class DaySummaryPanel
    {
        private readonly VisualElement _panel;
        private readonly Label _title;
        private readonly Label _body;
        private readonly VisualElement _starRow;

        public DaySummaryPanel(VisualElement root, Action onContinue)
        {
            _panel = new VisualElement { name = "DaySummary" };
            _panel.style.position = Position.Absolute;
            _panel.style.left = 0f;
            _panel.style.right = 0f;
            _panel.style.top = 0f;
            _panel.style.bottom = 0f;
            _panel.style.backgroundColor = UiStyle.BackdropDark;
            _panel.style.alignItems = Align.Center;
            _panel.style.justifyContent = Justify.Center;
            _panel.style.display = DisplayStyle.None;

            var box = new VisualElement();
            box.style.width = 480f;
            UiStyle.MakeModalCard(box, 28f, 32f);
            _panel.Add(box);

            var badge = new Label("TỔNG KẾT CA ĐÊM");
            badge.style.fontSize = 11f;
            badge.style.unityFontStyleAndWeight = FontStyle.Bold;
            badge.style.color = UiStyle.Orange;
            badge.style.unityTextAlign = TextAnchor.MiddleCenter;
            badge.style.marginBottom = 4f;
            box.Add(badge);

            _title = new Label();
            _title.AddToClassList("tc-text-shadow");
            _title.style.fontSize = 28f;
            _title.style.unityFontStyleAndWeight = FontStyle.Bold;
            _title.style.color = UiStyle.Gold;
            _title.style.unityTextAlign = TextAnchor.MiddleCenter;
            box.Add(_title);

            var statBox = new VisualElement();
            statBox.style.backgroundColor = UiStyle.InnerSurface;
            statBox.style.marginTop = 14f;
            statBox.style.marginBottom = 18f;
            statBox.style.paddingTop = 16f;
            statBox.style.paddingBottom = 16f;
            statBox.style.paddingLeft = 18f;
            statBox.style.paddingRight = 18f;
            UiStyle.Border(statBox, UiStyle.HairlineRim, 1f);
            UiStyle.Round(statBox, 12f);
            box.Add(statBox);

            _body = new Label();
            _body.style.fontSize = 16f;
            _body.style.color = UiStyle.Cream;
            _body.style.whiteSpace = WhiteSpace.Normal;
            _body.style.unityTextAlign = TextAnchor.MiddleCenter;
            statBox.Add(_body);

            _starRow = new VisualElement();
            _starRow.style.flexDirection = FlexDirection.Row;
            _starRow.style.justifyContent = Justify.Center;
            _starRow.style.marginBottom = 16f;
            _starRow.style.display = DisplayStyle.None;
            box.Add(_starRow);

            var button = new Button(() => onContinue?.Invoke()) { text = "Ngày mới" };
            UiStyle.StyleButton(button, true, 46f);
            button.style.fontSize = 18f;
            box.Add(button);

            root.Add(_panel);
        }

        public bool IsVisible => _panel.style.display.value == DisplayStyle.Flex;

        /// <summary>Text of the summary card for one finished day.</summary>
        public static string Describe(DaySummary summary, GameProgress progress, string extra = null)
        {
            string text = "Đã phục vụ: " + summary.Served + "\nKhách bỏ đi: " + summary.Failed
                + "\nTỉ lệ phục vụ: " + summary.ServedPercent + "%";
            if (summary.Earned > 0 || summary.Served > 0)
            {
                text += "\nDoanh thu: " + PriceList.Format(summary.Earned)
                    + "\nChất lượng trung bình: " + summary.AverageQuality + "  |  Hoàn hảo: " + summary.Perfect;
            }
            if (progress != null)
            {
                text += "\n\nTổng cộng: " + progress.TotalServed + " đơn  |  Ngày tốt nhất: " + progress.BestServedInADay + " đơn";
                text += "\nTiền đang có: " + PriceList.Format(progress.Money);
            }
            if (!string.IsNullOrEmpty(extra)) { text += "\n\n" + extra; }
            return text;
        }

        public void Show(DaySummary summary, GameProgress progress, string extra = null, int stars = -1)
        {
            _starRow.Clear();
            if (stars >= 0)
            {
                for (int i = 0; i < 5; i++)
                {
                    Image star = UiIcons.Make(i < stars ? UiIcons.StarFull : UiIcons.StarEmpty, 30f);
                    star.style.marginLeft = 3f;
                    star.style.marginRight = 3f;
                    _starRow.Add(star);
                }
                _starRow.style.display = DisplayStyle.Flex;
            }
            else { _starRow.style.display = DisplayStyle.None; }
            _title.text = "Hết ngày " + summary.Day;
            _body.text = Describe(summary, progress, extra);
            _panel.style.display = DisplayStyle.Flex;
        }

        public void Hide() { _panel.style.display = DisplayStyle.None; }
    }
}
