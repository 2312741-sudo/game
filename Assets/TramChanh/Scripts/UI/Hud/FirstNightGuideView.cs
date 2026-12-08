using System;
using TramChanh.UI.Menu;
using UnityEngine;
using UnityEngine.UIElements;

namespace TramChanh.UI.Hud
{
    /// <summary>
    /// Compact bottom-right tutorial card bound to <see cref="FirstNightGuideModel"/> during Night 1.
    /// Never catches pointer clicks so gameplay mouse controls stay unobstructed.
    /// </summary>
    public sealed class FirstNightGuideView : IDisposable
    {
        private readonly FirstNightGuideModel _model;
        private readonly VisualElement _panel;
        private readonly Label _badge;
        private readonly Label _title;
        private readonly Label _body;
        private readonly VisualElement _fill;
        private bool _enabled = true;
        private bool _disposed;

        public FirstNightGuideView(VisualElement root, FirstNightGuideModel model)
        {
            if (root == null) { throw new ArgumentNullException(nameof(root)); }
            _model = model ?? throw new ArgumentNullException(nameof(model));

            _panel = new VisualElement { name = "FirstNightGuide" };
            _panel.pickingMode = PickingMode.Ignore;
            _panel.style.position = Position.Absolute;
            _panel.style.right = HudTheme.Margin;
            _panel.style.bottom = 22f;
            _panel.style.width = 368f;
            UiStyle.MakeCard(_panel, 14f, 14f);

            var header = new VisualElement();
            header.pickingMode = PickingMode.Ignore;
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.marginBottom = 5f;

            Image icon = UiIcons.Make(UiIcons.Goal, 22f);
            icon.style.marginRight = 8f;
            header.Add(icon);

            _badge = HudTheme.NewLabel(11f, UiStyle.Gold, true);
            _badge.style.backgroundColor = new Color(0.96f, 0.48f, 0.10f, 0.24f);
            _badge.style.paddingTop = 2f; _badge.style.paddingBottom = 2f;
            _badge.style.paddingLeft = 8f; _badge.style.paddingRight = 8f;
            UiStyle.Round(_badge, 5f);
            UiStyle.Border(_badge, new Color(0.96f, 0.48f, 0.10f, 0.55f), 1f);
            header.Add(_badge);
            _panel.Add(header);

            _title = HudTheme.NewLabel(16f, UiStyle.Cream, true);
            _title.name = "GuideStepTitle";
            _title.style.marginBottom = 6f;
            _panel.Add(_title);

            var track = new VisualElement();
            track.pickingMode = PickingMode.Ignore;
            track.style.height = 7f;
            track.style.backgroundColor = HudTheme.Track;
            track.style.marginBottom = 8f;
            track.style.overflow = Overflow.Hidden;
            UiStyle.Round(track, 3.5f);

            _fill = new VisualElement { name = "GuideProgressFill" };
            _fill.pickingMode = PickingMode.Ignore;
            _fill.style.height = Length.Percent(100f);
            _fill.style.backgroundColor = UiStyle.Orange;
            UiStyle.Round(_fill, 3.5f);
            track.Add(_fill);
            _panel.Add(track);

            _body = HudTheme.NewLabel(13.5f, HudTheme.TextDim);
            _body.name = "GuideStepBody";
            _body.style.marginBottom = 7f;
            _panel.Add(_body);

            UiStyle.AddDivider(_panel, 4f);

            Label footer = HudTheme.NewLabel(11f, new Color(0.75f, 0.85f, 0.82f, 0.72f));
            footer.text = "[H] Sổ tay hướng dẫn  ·  Tắt gợi ý trong Esc";
            _panel.Add(footer);

            root.Add(_panel);
            _model.Changed += Render;
            Render();
        }

        public bool Enabled
        {
            get => _enabled;
            set
            {
                if (_enabled == value) { return; }
                _enabled = value;
                Render();
            }
        }

        public bool IsVisible => _panel.style.display.value == DisplayStyle.Flex;
        public string TitleText => _title.text;
        public string BodyText => _body.text;

        public void Tick()
        {
            if (_disposed || !_enabled) { return; }
            _model.Tick();
        }

        public void Dispose()
        {
            if (_disposed) { return; }
            _disposed = true;
            _model.Changed -= Render;
            _panel.RemoveFromHierarchy();
        }

        private void Render()
        {
            if (_disposed) { return; }
            bool show = _enabled && _model.IsVisible;
            _panel.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show) { return; }
            _badge.text = _model.Badge;
            _title.text = _model.Title;
            _body.text = _model.Body;
            _fill.style.width = Length.Percent(Mathf.Clamp01(_model.ProgressFraction) * 100f);
        }
    }
}
