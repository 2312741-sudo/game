using TramChanh.Orders;
using TramChanh.UI.Menu;
using UnityEngine;
using UnityEngine.UIElements;

namespace TramChanh.UI.Hud
{
    /// <summary>How an order stage reads at a glance; drives the colour edge of an order card.</summary>
    public enum StageTone { Waiting, Working, Ready, Done, Failed }

    /// <summary>
    /// Modern smoked-glass HUD style tokens shared across orders, held-item card, toast banners, clock readout,
    /// prompts, and crosshair. Presentation only: zero game logic.
    /// </summary>
    public static class HudTheme
    {
        public const float TitleSize = 15.5f;
        public const float BodySize = 14f;
        public const float SmallSize = 12f;
        public const float ReadoutSize = 18.5f;
        public const float PromptSize = 19.5f;
        public const float ReasonSize = 14.5f;

        public const float Margin = 18f;
        public const float LeftColumnTop = 58f;
        public const float RightColumnTop = 58f;
        public const float NoticeTop = 66f;

        public static readonly Color Text = UiStyle.Cream;
        public static readonly Color TextDim = UiStyle.Dim;
        public static readonly Color Hint = UiStyle.Gold;
        public static readonly Color Edge = UiStyle.Orange;
        public static readonly Color PrimaryCard = new Color(0.96f, 0.50f, 0.12f, 0.18f);
        public static readonly Color PlainCard = new Color(1f, 1f, 1f, 0.045f);
        public static readonly Color Reason = new Color(1f, 0.72f, 0.55f, 1f);
        public static readonly Color ReasonFill = new Color(0.55f, 0.14f, 0.10f, 0.62f);
        public static readonly Color ToastGood = new Color(0.08f, 0.34f, 0.22f, 0.94f);
        public static readonly Color ToastBad = new Color(0.48f, 0.12f, 0.10f, 0.94f);
        public static readonly Color Track = new Color(1f, 1f, 1f, 0.12f);

        public static StageTone ToneFor(OrderStatus status)
        {
            switch (status)
            {
                case OrderStatus.Ready:
                case OrderStatus.PickedUpByLobby:
                    return StageTone.Ready;
                case OrderStatus.Delivered:
                case OrderStatus.Completed:
                    return StageTone.Done;
                case OrderStatus.Failed:
                    return StageTone.Failed;
                case OrderStatus.SentToStall:
                case OrderStatus.InPreparation:
                    return StageTone.Working;
                default:
                    return StageTone.Waiting;
            }
        }

        public static Color ToneColor(StageTone tone)
        {
            switch (tone)
            {
                case StageTone.Ready: return new Color(0.24f, 0.84f, 0.44f, 1f);
                case StageTone.Done: return new Color(0.52f, 0.72f, 0.64f, 1f);
                case StageTone.Failed: return new Color(0.94f, 0.26f, 0.20f, 1f);
                case StageTone.Working: return Edge;
                default: return UiStyle.Gold;
            }
        }

        public static Color PatienceColor(PatienceLevel level)
        {
            switch (level)
            {
                case PatienceLevel.Danger: return new Color(0.94f, 0.22f, 0.18f, 0.96f);
                case PatienceLevel.Warning: return new Color(0.98f, 0.68f, 0.14f, 0.96f);
                default: return new Color(0.24f, 0.84f, 0.44f, 0.96f);
            }
        }

        public static Color ToastColor(bool positive) => positive ? ToastGood : ToastBad;

        public static Label NewLabel(float size, Color color, bool bold = false)
        {
            var label = new Label();
            label.pickingMode = PickingMode.Ignore;
            label.AddToClassList("tc-text-shadow");
            label.style.fontSize = size;
            label.style.color = color;
            label.style.whiteSpace = WhiteSpace.Normal;
            if (bold) { label.style.unityFontStyleAndWeight = FontStyle.Bold; }
            return label;
        }

        /// <summary>Smoked-glass HUD card, absolute positioned, pointer-transparent.</summary>
        public static VisualElement NewPanel(float width)
        {
            var panel = new VisualElement();
            panel.pickingMode = PickingMode.Ignore;
            panel.style.position = Position.Absolute;
            panel.style.width = width;
            UiStyle.MakeCard(panel, 14f, 12f);
            return panel;
        }

        public static void StyleToast(Label label, float width, bool positive)
        {
            label.pickingMode = PickingMode.Ignore;
            label.AddToClassList("tc-text-shadow");
            label.style.position = Position.Absolute;
            label.style.left = Length.Percent(50f);
            label.style.width = width;
            label.style.marginLeft = -width * 0.5f;
            label.style.fontSize = 19f;
            label.style.color = Color.white;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.paddingTop = 10f; label.style.paddingBottom = 10f;
            label.style.paddingLeft = 18f; label.style.paddingRight = 18f;
            UiStyle.Round(label, 12f);
            UiStyle.Border(label, new Color(1f, 1f, 1f, 0.24f), 1f);
            label.style.backgroundColor = ToastColor(positive);
        }

        /// <summary>Top-center smoked-glass capsule for game clock, weather, reputation stars, and daily goal.</summary>
        public static void StyleReadout(Label label)
        {
            label.pickingMode = PickingMode.Ignore;
            label.AddToClassList("tc-text-shadow");
            label.style.position = Position.Absolute;
            label.style.top = 12f;
            label.style.left = Length.Percent(50f);
            label.style.width = 620f;
            label.style.marginLeft = -310f;
            label.style.fontSize = ReadoutSize;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.color = UiStyle.Gold;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            UiStyle.MakePill(label, 9f, 20f);
        }

        /// <summary>Compact translucent corner pill (controls legend, [H]/[F1] shortcuts).</summary>
        public static void StyleChip(Label label, float size)
        {
            label.pickingMode = PickingMode.Ignore;
            label.AddToClassList("tc-text-shadow");
            label.style.position = Position.Absolute;
            label.style.top = 14f;
            label.style.fontSize = size;
            label.style.color = UiStyle.Dim;
            UiStyle.MakePill(label, 6f, 13f);
            label.style.opacity = 0.92f;
        }

        public static void StyleReason(Label label)
        {
            label.pickingMode = PickingMode.Ignore;
            label.style.fontSize = ReasonSize;
            label.style.color = Reason;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.backgroundColor = ReasonFill;
            label.style.marginTop = 5f;
            label.style.paddingTop = 4f; label.style.paddingBottom = 4f;
            label.style.paddingLeft = 12f; label.style.paddingRight = 12f;
            UiStyle.Round(label, 8f);
            UiStyle.Border(label, new Color(1f, 0.45f, 0.35f, 0.35f), 1f);
        }

        public static void SetReasonText(Label label, string text)
        {
            label.text = text ?? string.Empty;
            label.style.display = string.IsNullOrEmpty(label.text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        public static void StyleProgress(ProgressBar bar)
        {
            bar.pickingMode = PickingMode.Ignore;
            bar.style.marginTop = 6f;
            VisualElement fill = bar.Q<VisualElement>(className: "unity-progress-bar__progress");
            if (fill != null)
            {
                fill.style.backgroundColor = UiStyle.Orange;
                UiStyle.ApplySkin(fill, "UI_Progress_Fill", 8);
            }
            VisualElement background = bar.Q<VisualElement>(className: "unity-progress-bar__background");
            if (background != null)
            {
                background.style.backgroundColor = Track;
                UiStyle.Border(background, UiStyle.HairlineRim, 1f);
                UiStyle.ApplySkin(background, "UI_Progress_Track", 8);
            }
            Label title = bar.Q<Label>(className: "unity-progress-bar__title");
            if (title != null)
            {
                title.AddToClassList("tc-text-shadow");
                title.style.color = Color.white;
                title.style.unityFontStyleAndWeight = FontStyle.Bold;
            }
        }

        public static void StyleCrosshair(VisualElement dot, bool active)
        {
            dot.pickingMode = PickingMode.Ignore;
            float size = active ? 13f : 7f;
            dot.style.width = size; dot.style.height = size;
            dot.style.marginLeft = -size * 0.5f; dot.style.marginTop = -size * 0.5f;
            dot.style.backgroundColor = active ? new Color(1f, 0.62f, 0.16f, 0.95f) : new Color(1f, 1f, 1f, 0.82f);
            UiStyle.Round(dot, size * 0.5f);
            UiStyle.Border(dot, active ? Color.white : new Color(0f, 0f, 0f, 0.50f), active ? 2f : 1f);
        }
    }
}
