using System;
using TramChanh.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace TramChanh.UI.Menu
{
    /// <summary>
    /// Pause overlay: Resume, volume (master, effects, ambient) and look-speed sliders, key-hint toggle, graphics quality dropdown, Defaults, Credits, Quit. Pure view; the owner decides when to show it
    /// and what Resume, Credits and Quit do, so it can be tested without a scene.
    /// </summary>
    public sealed class PauseMenu
    {
        private readonly VisualElement _panel;
        private readonly Slider _volume;
        private readonly Slider _look;
        private readonly Slider _sfx;
        private readonly Slider _ambient;
        private readonly Toggle _hints;
        private readonly DropdownField _quality;
        private readonly Action _changed;
        private readonly Action<int> _applyQuality;
        private readonly int _qualityCount;
        private readonly Label _info;
        private readonly GameSettings _settings;

        public PauseMenu(VisualElement root, GameSettings settings, Action onResume, Action onCredits, Action onQuit, Action onSettingsChanged,
            string titleText = "TẠM DỪNG", string primaryText = "Tiếp tục", string hintText = "Esc: tiếp tục",
            Action<int> applyQuality = null, string[] qualityNames = null,
            Action onGuide = null, string guideText = "Cốt truyện & Hướng dẫn")
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _changed = onSettingsChanged;
            _applyQuality = applyQuality ?? GraphicsQuality.Apply;
            bool isTitle = string.Equals(titleText, "TRẠM CHANH", StringComparison.OrdinalIgnoreCase);

            _panel = new VisualElement { name = "PauseMenu" };
            _panel.style.position = Position.Absolute;
            _panel.style.left = 0f;
            _panel.style.right = 0f;
            _panel.style.top = 0f;
            _panel.style.bottom = 0f;
            _panel.style.backgroundColor = isTitle ? new Color(0.01f, 0.025f, 0.03f, 0.25f) : UiStyle.BackdropDark;
            _panel.style.alignItems = isTitle ? Align.FlexStart : Align.Center;
            _panel.style.justifyContent = Justify.Center;
            if (isTitle)
            {
                _panel.style.paddingLeft = 52f;
                Texture2D vignette = UiStyle.LoadSkin("UI_Title_Vignette");
                if (vignette != null) { _panel.style.backgroundImage = new StyleBackground(vignette); }
            }
            _panel.style.display = DisplayStyle.None;

            var box = new VisualElement();
            box.style.width = isTitle ? 430f : 450f;
            box.style.maxHeight = Length.Percent(92f);
            UiStyle.MakeModalCard(box, 26f, 30f);
            _panel.Add(box);

            // Title or Logo Branding
            if (isTitle)
            {
                var logoHeader = new VisualElement();
                logoHeader.style.alignItems = Align.Center;
                logoHeader.style.marginBottom = 14f;

                var logoTitle = new Label("TRẠM CHANH");
                logoTitle.AddToClassList("tc-text-shadow");
                logoTitle.style.fontSize = 36f;
                logoTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
                logoTitle.style.color = UiStyle.Gold;
                logoTitle.style.unityTextAlign = TextAnchor.MiddleCenter;
                logoHeader.Add(logoTitle);

                var subtitleBadge = new Label("TIỆM TRÀ & BÁNH NƯỚNG PHỐ VIỆT");
                subtitleBadge.style.fontSize = 10.5f;
                subtitleBadge.style.unityFontStyleAndWeight = FontStyle.Bold;
                subtitleBadge.style.color = UiStyle.Gold;
                subtitleBadge.style.backgroundColor = new Color(0.96f, 0.48f, 0.10f, 0.22f);
                subtitleBadge.style.paddingTop = 4f;
                subtitleBadge.style.paddingBottom = 4f;
                subtitleBadge.style.paddingLeft = 12f;
                subtitleBadge.style.paddingRight = 12f;
                UiStyle.Round(subtitleBadge, 6f);
                UiStyle.Border(subtitleBadge, new Color(0.96f, 0.48f, 0.10f, 0.55f), 1f);
                subtitleBadge.style.marginTop = 5f;
                logoHeader.Add(subtitleBadge);

                box.Add(logoHeader);
            }
            else
            {
                var title = new Label(titleText);
                title.AddToClassList("tc-text-shadow");
                title.style.fontSize = 26f;
                title.style.unityFontStyleAndWeight = FontStyle.Bold;
                title.style.color = UiStyle.Gold;
                title.style.unityTextAlign = TextAnchor.MiddleCenter;
                title.style.marginBottom = 10f;
                box.Add(title);
            }

            UiStyle.AddDivider(box, 6f);

            _info = new Label(string.Empty);
            _info.style.color = new Color(0.90f, 0.95f, 0.90f, 0.85f);
            _info.style.fontSize = 14f;
            _info.style.unityTextAlign = TextAnchor.MiddleCenter;
            _info.style.marginBottom = 8f;
            _info.style.display = DisplayStyle.None;
            box.Add(_info);

            box.Add(MakeButton(primaryText, onResume, true));
            if (onGuide != null)
            {
                Button guideButton = MakeButton(guideText, onGuide, false);
                guideButton.name = "GuideButton";
                box.Add(guideButton);
            }

            // Options scroll when the window is short, so the buttons below always stay reachable.
            var options = new ScrollView(ScrollViewMode.Vertical);
            options.style.flexShrink = 1f;
            options.style.maxHeight = onGuide != null ? 240f : 330f;
            box.Add(options);

            _volume = MakeSlider(options, "Âm lượng", GameSettings.MinVolume, GameSettings.MaxVolume, settings.MasterVolume,
                value => { _settings.MasterVolume = value; onSettingsChanged?.Invoke(); }, "MasterVolume");
            _sfx = MakeSlider(options, "Âm hiệu ứng", GameSettings.MinVolume, GameSettings.MaxVolume, settings.SfxVolume,
                SetSfxVolume, "SfxVolume");
            _ambient = MakeSlider(options, "Âm nền", GameSettings.MinVolume, GameSettings.MaxVolume, settings.AmbientVolume,
                SetAmbientVolume, "AmbientVolume");
            _look = MakeSlider(options, "Tốc độ xoay chuột", GameSettings.MinLookScale, GameSettings.MaxLookScale, settings.LookScale,
                value => { _settings.LookScale = value; onSettingsChanged?.Invoke(); }, "LookScale");

            _hints = new Toggle("Hiện gợi ý phím") { name = "ShowKeyHints", value = settings.ShowKeyHints };
            _hints.style.marginTop = 12f;
            _hints.style.color = UiStyle.Gold;
            _hints.style.fontSize = 15f;
            _hints.RegisterValueChangedCallback(e => SetShowKeyHints(e.newValue));
            options.Add(_hints);

            string[] names = qualityNames ?? QualitySettings.names ?? new string[0];
            _qualityCount = names.Length;
            var qualityLabel = new Label("Chất lượng đồ hoạ");
            qualityLabel.style.color = new Color(0.99f, 0.85f, 0.45f, 1f);
            qualityLabel.style.fontSize = 15f;
            qualityLabel.style.marginTop = 10f;
            qualityLabel.style.marginBottom = 2f;
            options.Add(qualityLabel);
            _quality = new DropdownField(new System.Collections.Generic.List<string>(names), QualityIndex(settings.QualityLevel)) { name = "QualityLevel" };
            _quality.SetEnabled(names.Length > 1);
            _quality.RegisterValueChangedCallback(e => SetQualityLevel(_quality.index));
            options.Add(_quality);

            box.Add(MakeButton("Mặc định", ResetToDefaults, false));
            box.Add(MakeButton("Ghi công (Credits)", onCredits, false));
            box.Add(MakeButton("Thoát game", onQuit, false));

            var hint = new Label(hintText);
            hint.style.fontSize = 13f;
            hint.style.color = new Color(0.80f, 0.90f, 0.84f, 0.70f);
            hint.style.unityTextAlign = TextAnchor.MiddleCenter;
            hint.style.marginTop = 12f;
            box.Add(hint);

            root.Add(_panel);
        }

        /// <summary>Small line under the title, for example the current day and lifetime totals. Empty hides it.</summary>
        public void SetInfo(string text)
        {
            _info.text = text ?? string.Empty;
            _info.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>Sets and saves-through the effects volume (the owner saves in onSettingsChanged).</summary>
        public void SetSfxVolume(float value)
        {
            _settings.SfxVolume = value;
            _sfx.SetValueWithoutNotify(_settings.SfxVolume);
            _changed?.Invoke();
        }

        public void SetAmbientVolume(float value)
        {
            _settings.AmbientVolume = value;
            _ambient.SetValueWithoutNotify(_settings.AmbientVolume);
            _changed?.Invoke();
        }

        public void SetShowKeyHints(bool value)
        {
            _settings.ShowKeyHints = value;
            _hints.SetValueWithoutNotify(_settings.ShowKeyHints);
            _changed?.Invoke();
        }

        /// <summary>Picks a quality level (index into the dropdown), applies it and reports the change. Ignored when the project has fewer than two levels.</summary>
        public void SetQualityLevel(int level)
        {
            if (_qualityCount <= 1) { return; }
            _settings.QualityLevel = level;
            _applyQuality(_settings.QualityLevel);
            _quality.SetValueWithoutNotify(_quality.choices[QualityIndex(_settings.QualityLevel)]);
            _changed?.Invoke();
        }

        /// <summary>What the Defaults button does: every option, including effects, ambient, key hints and quality, goes back to its default.</summary>
        public void ResetToDefaults()
        {
            _settings.ResetToDefaults();
            if (_qualityCount > 1) { _applyQuality(_settings.QualityLevel); }
            SyncSliders();
            _changed?.Invoke();
        }

        public bool IsVisible => _panel.style.display.value == DisplayStyle.Flex;

        public void SetVisible(bool visible)
        {
            if (visible == IsVisible) { return; }
            if (visible) { SyncSliders(); }
            _panel.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void SyncSliders()
        {
            _volume.SetValueWithoutNotify(_settings.MasterVolume);
            _look.SetValueWithoutNotify(_settings.LookScale);
            _sfx.SetValueWithoutNotify(_settings.SfxVolume);
            _ambient.SetValueWithoutNotify(_settings.AmbientVolume);
            _hints.SetValueWithoutNotify(_settings.ShowKeyHints);
            if (_qualityCount > 0) { _quality.SetValueWithoutNotify(_quality.choices[QualityIndex(_settings.QualityLevel)]); }
        }

        private int QualityIndex(int saved)
        {
            if (_qualityCount <= 0) { return 0; }
            int level = saved >= 0 ? saved : GraphicsQuality.Resolve(saved);
            return level >= _qualityCount ? _qualityCount - 1 : (level < 0 ? 0 : level);
        }

        private static Button MakeButton(string text, Action onClick, bool isPrimary = false)
        {
            var button = new Button(() => onClick?.Invoke()) { text = text };
            UiStyle.StyleButton(button, isPrimary, isPrimary ? 46f : 38f);
            button.style.fontSize = isPrimary ? 18f : 15f;
            button.style.marginTop = 7f;
            button.style.marginLeft = 0f;
            button.style.marginRight = 0f;
            return button;
        }

        private static Slider MakeSlider(VisualElement parent, string caption, float min, float max, float value, Action<float> onChanged, string name = null)
        {
            var label = new Label(caption);
            label.style.color = new Color(0.99f, 0.85f, 0.45f, 1f); // Warm Lime Accent
            label.style.fontSize = 15f;
            label.style.marginTop = 10f;
            label.style.marginBottom = 2f;
            parent.Add(label);

            var slider = new Slider(min, max) { value = value };
            if (name != null) { slider.name = name; }
            slider.style.height = 24f;
            StyleSliderParts(slider);
            slider.RegisterValueChangedCallback(e => onChanged(e.newValue));
            parent.Add(slider);
            return slider;
        }

        /// <summary>The default knob is a thin 8 x 18 px bar that is hard to see and to grab; draw a round orange knob on a thicker track.</summary>
        private static void StyleSliderParts(Slider slider)
        {
            VisualElement tracker = slider.Q(className: BaseSlider<float>.trackerUssClassName);
            if (tracker != null)
            {
                tracker.style.height = 6f;
                tracker.style.marginTop = -3f;
                tracker.style.backgroundColor = new Color(1f, 1f, 1f, 0.22f);
                tracker.style.borderTopWidth = 0f; tracker.style.borderBottomWidth = 0f; tracker.style.borderLeftWidth = 0f; tracker.style.borderRightWidth = 0f;
                tracker.style.borderTopLeftRadius = 3f; tracker.style.borderTopRightRadius = 3f; tracker.style.borderBottomLeftRadius = 3f; tracker.style.borderBottomRightRadius = 3f;
            }
            VisualElement dragger = slider.Q(className: BaseSlider<float>.draggerUssClassName);
            if (dragger != null)
            {
                const float knob = 18f;
                dragger.style.width = knob;
                dragger.style.height = knob;
                dragger.style.marginTop = -knob / 2f;
                dragger.style.backgroundColor = UiStyle.Orange;
                Color edge = UiStyle.Cream;
                dragger.style.borderTopWidth = 2f; dragger.style.borderBottomWidth = 2f; dragger.style.borderLeftWidth = 2f; dragger.style.borderRightWidth = 2f;
                dragger.style.borderTopColor = edge; dragger.style.borderBottomColor = edge; dragger.style.borderLeftColor = edge; dragger.style.borderRightColor = edge;
                dragger.style.borderTopLeftRadius = knob / 2f; dragger.style.borderTopRightRadius = knob / 2f;
                dragger.style.borderBottomLeftRadius = knob / 2f; dragger.style.borderBottomRightRadius = knob / 2f;
            }
        }
    }
}
