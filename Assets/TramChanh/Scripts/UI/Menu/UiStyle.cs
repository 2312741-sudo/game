using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace TramChanh.UI.Menu
{
    /// <summary>
    /// Central smoked-glass theme and 9-slice skin loader for all menus and HUD panels.
    /// Falls back cleanly to rounded solid styles in headless EditMode tests when skin assets are absent.
    /// </summary>
    public static class UiStyle
    {
        private const string SkinFolder = "UI/Skin/";
        private static readonly Dictionary<string, Texture2D> SkinCache = new Dictionary<string, Texture2D>();

        public static readonly Color Card = new Color(0.045f, 0.088f, 0.096f, 0.90f);
        public static readonly Color CardEdge = new Color(0.98f, 0.72f, 0.34f, 0.32f);
        public static readonly Color InnerSurface = new Color(0.030f, 0.060f, 0.068f, 0.78f);
        public static readonly Color BackdropDark = new Color(0.015f, 0.032f, 0.040f, 0.72f);
        public static readonly Color HairlineRim = new Color(1f, 1f, 1f, 0.12f);
        public static readonly Color Gold = new Color(1.0f, 0.84f, 0.36f, 1f);
        public static readonly Color Cream = new Color(0.95f, 0.97f, 0.96f, 1f);
        public static readonly Color Dim = new Color(0.76f, 0.84f, 0.82f, 0.88f);
        public static readonly Color Orange = new Color(0.96f, 0.48f, 0.10f, 1f);
        public static readonly Color OrangeHover = new Color(1f, 0.58f, 0.20f, 1f);
        public static readonly Color Green = new Color(0.09f, 0.18f, 0.19f, 0.95f);
        public static readonly Color GreenHover = new Color(0.14f, 0.26f, 0.27f, 0.98f);

        public static Texture2D LoadSkin(string name)
        {
            if (string.IsNullOrEmpty(name)) { return null; }
            if (SkinCache.TryGetValue(name, out Texture2D cached)) { return cached; }
            Texture2D tex = Resources.Load<Texture2D>(SkinFolder + name);
            if (tex != null) { SkinCache[name] = tex; }
            return tex;
        }

        public static void ApplySkin(VisualElement e, string skinName, int slicePx, float sliceScale = 1f)
        {
            Texture2D tex = LoadSkin(skinName);
            if (tex == null) { return; }
            e.style.backgroundColor = Color.clear;
            e.style.backgroundImage = new StyleBackground(tex);
            e.style.unitySliceLeft = slicePx;
            e.style.unitySliceRight = slicePx;
            e.style.unitySliceTop = slicePx;
            e.style.unitySliceBottom = slicePx;
            e.style.unitySliceScale = sliceScale;
            Border(e, Color.clear, 0f);
        }

        public static void Border(VisualElement e, Color color, float width)
        {
            e.style.borderTopWidth = width; e.style.borderBottomWidth = width; e.style.borderLeftWidth = width; e.style.borderRightWidth = width;
            e.style.borderTopColor = color; e.style.borderBottomColor = color; e.style.borderLeftColor = color; e.style.borderRightColor = color;
        }

        public static void Round(VisualElement e, float radius)
        {
            e.style.borderTopLeftRadius = radius; e.style.borderTopRightRadius = radius;
            e.style.borderBottomLeftRadius = radius; e.style.borderBottomRightRadius = radius;
        }

        /// <summary>Smoked night-glass HUD card with soft drop shadow and frosted hairline edge.</summary>
        public static void MakeCard(VisualElement e, float radius = 14f, float padding = 14f)
        {
            e.AddToClassList("tc-card-glass");
            e.style.backgroundColor = Card;
            Border(e, CardEdge, 1f);
            Round(e, radius);
            e.style.paddingTop = padding + 2f; e.style.paddingBottom = padding + 2f;
            e.style.paddingLeft = padding + 6f; e.style.paddingRight = padding + 6f;
            ApplySkin(e, "UI_Card_Glass", 28);
        }

        /// <summary>Elevated modal card with top amber gleam and deep ambient drop shadow.</summary>
        public static void MakeModalCard(VisualElement e, float paddingTop = 26f, float paddingSides = 30f)
        {
            e.AddToClassList("tc-card-glass");
            e.style.backgroundColor = new Color(0.045f, 0.085f, 0.095f, 0.96f);
            Border(e, new Color(0.98f, 0.62f, 0.22f, 0.50f), 1.5f);
            Round(e, 18f);
            e.style.paddingTop = paddingTop;
            e.style.paddingBottom = paddingTop - 2f;
            e.style.paddingLeft = paddingSides;
            e.style.paddingRight = paddingSides;
            ApplySkin(e, "UI_Card_Modal", 34);
        }

        /// <summary>Sleek smoked-glass capsule pill for status clock, corner hints, and tags.</summary>
        public static void MakePill(VisualElement e, float padV = 8f, float padH = 16f)
        {
            e.style.backgroundColor = Card;
            Border(e, CardEdge, 1f);
            Round(e, 20f);
            e.style.paddingTop = padV;
            e.style.paddingBottom = padV;
            e.style.paddingLeft = padH;
            e.style.paddingRight = padH;
            ApplySkin(e, "UI_Pill_Dark", 22);
        }

        public static void AddDivider(VisualElement parent, float marginV = 8f)
        {
            var line = new VisualElement();
            line.pickingMode = PickingMode.Ignore;
            line.style.height = 1f;
            line.style.marginTop = marginV;
            line.style.marginBottom = marginV;
            line.style.backgroundColor = HairlineRim;
            parent.Add(line);
        }

        /// <summary>Modern gradient/glass button with hover illumination and subtle lift.</summary>
        public static void StyleButton(Button button, bool primary, float minHeight = 42f)
        {
            string normalSkin = primary ? "UI_Btn_Primary" : "UI_Btn_Secondary";
            string hoverSkin = primary ? "UI_Btn_Primary_Hover" : "UI_Btn_Secondary_Hover";
            Color normal = primary ? Orange : Green;
            Color hover = primary ? OrangeHover : GreenHover;

            button.AddToClassList("tc-btn");
            button.style.backgroundColor = normal;
            button.style.color = primary ? Color.white : Cream;
            button.style.unityFontStyleAndWeight = primary ? FontStyle.Bold : FontStyle.Normal;
            button.style.fontSize = primary ? 16.5f : 14.5f;
            button.style.minHeight = minHeight;
            button.style.paddingLeft = 14f;
            button.style.paddingRight = 14f;
            Round(button, 10f);
            Border(button, primary ? new Color(1f, 0.72f, 0.36f, 0.75f) : HairlineRim, 1f);
            button.style.marginLeft = 4f;
            button.style.marginRight = 4f;

            ApplySkin(button, normalSkin, 20);
            button.RegisterCallback<PointerEnterEvent>(_ =>
            {
                if (LoadSkin(hoverSkin) != null) { ApplySkin(button, hoverSkin, 20); }
                else { button.style.backgroundColor = hover; }
            });
            button.RegisterCallback<PointerLeaveEvent>(_ =>
            {
                if (LoadSkin(normalSkin) != null) { ApplySkin(button, normalSkin, 20); }
                else { button.style.backgroundColor = normal; }
            });
        }
    }
}
