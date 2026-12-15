// rts/src/Game/Assets/Scripts/Hud/MenuArt.cs
// Shared uGUI construction for the front end and match overlays. Layout coordinates run
// right and down from the upper left, in reference pixels. All art ignores pointer input.
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Rts.Game.Hud
{
    /// <summary>Menu palette, icons, type and common actions.</summary>
    internal static class MenuArt
    {
        /// <summary>Anchor and pivot at the top left.</summary>
        internal static readonly Vector2 Top = new Vector2(0, 1);
        /// <summary>Background and primary ink, 8-bit sRGB.</summary>
        internal static readonly Color Ink = new Color32(9, 23, 41, 255);
        /// <summary>Surface for controls in their resting state.</summary>
        internal static readonly Color Tile = new Color32(30, 54, 78, 245);
        /// <summary>Separators and edge details.</summary>
        internal static readonly Color Line = new Color32(76, 105, 130, 180);
        /// <summary>Primary actions and titles.</summary>
        internal static readonly Color Gold = new Color32(255, 204, 105, 255);
        /// <summary>Default foreground.</summary>
        internal static readonly Color Light = new Color32(249, 248, 235, 255);
        /// <summary>Secondary information.</summary>
        internal static readonly Color Soft = new Color32(182, 206, 222, 255);
        /// <summary>Live indicators and progress.</summary>
        internal static readonly Color Mint = new Color32(102, 232, 209, 255);
        /// <summary>Warning and loss indicators.</summary>
        internal static readonly Color Coral = new Color32(255, 146, 122, 255);
        /// <summary>Cached title font, loaded on first use.</summary>
        private static Font _bold;

        /// <summary>Fills the parent with zero padding.</summary>
        internal static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one * 0.5f;
            rect.sizeDelta = rect.anchoredPosition = Vector2.zero;
        }

        /// <summary>Full-screen layer. Only blockers intercept the pointer.</summary>
        internal static RectTransform Layer(Transform parent, string name, Color tint, bool blocker = true)
        {
            // The scrim also stops world clicks through modal panels.
            Image layer = HudBuild.Image(parent, name, Top, Vector2.zero, Vector2.zero, tint);
            Stretch(layer.rectTransform);
            layer.raycastTarget = blocker;
            return layer.rectTransform;
        }

        /// <summary>Rectangular fill at a fixed location in reference pixels.</summary>
        internal static Image Box(Transform parent, float x, float y, float w, float h, Color color)
        {
            return HudBuild.Image(parent, "Surface", Top, new Vector2(x, -y), new Vector2(w, h), color);
        }

        /// <summary>Static texture or runtime map. The latter is supplied by the caller.</summary>
        internal static RawImage Art(Transform parent, string key, float x, float y, float w, float h, Color tint)
        {
            // The shared atlas stays intact. UVs select individual portraits.
            RawImage image = HudBuild.Rect(parent, key ?? "Map preview", Top, new Vector2(x, -y), new Vector2(w, h)).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.color = tint;
            if (key != null) image.texture = Resources.Load<Texture2D>("Solstice/" + key);
            return image;
        }

        /// <summary>Use a single aspect-preserving painting behind all three front-end screens.</summary>
        internal static RawImage Horizon(Transform parent)
        {
            // Size from the centre so wider displays crop top and bottom evenly.
            RawImage image = Art(parent, "Horizon", 0, 0, 1920, 1080, Color.white);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = image.rectTransform.pivot = Vector2.one * 0.5f;
            // The texture fills the canvas without stretching.
            AspectRatioFitter fit = image.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = 16f / 9f;
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            image.transform.SetAsFirstSibling();
            return image;
        }

        /// <summary>Plain labels that fit their text area, including player-supplied file names.</summary>
        internal static Text Label(Transform parent, string value, float x, float y, float w, float h, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, bool bold = true)
        {
            // Dynamic game data is never interpreted as rich text.
            Text text = HudBuild.Text(parent, "Label", Top, new Vector2(x, -y), new Vector2(w, h), size, align);
            if (bold)
            {
                if (_bold == null) _bold = Resources.Load<Font>("Solstice/SpaceGrotesk_700Bold");
                if (_bold != null) text.font = _bold;
            }
            text.supportRichText = false;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Min(14, size);
            text.resizeTextMaxSize = size;
            text.color = color;
            text.text = value;
            return text;
        }

        /// <summary>Visible pointer, selection, press and disabled states for uGUI actions.</summary>
        internal static void Style(Button button)
        {
            // Multipliers applied by uGUI to the button background.
            ColorBlock colors = button.colors;
            // Keep channels in the unit interval before applying the highlight multiplier.
            colors.colorMultiplier = 1.5f;
            colors.normalColor = new Color(2f / 3f, 2f / 3f, 2f / 3f, 2f / 3f);
            colors.highlightedColor = new Color(1f, 0.97f, 0.91f, 2f / 3f);
            colors.selectedColor = new Color(0.86f, 0.85f, 0.82f, 2f / 3f);
            colors.pressedColor = new Color(0.49f, 0.52f, 0.56f, 2f / 3f);
            colors.disabledColor = new Color(0.39f, 0.41f, 0.46f, 0.52f);
            colors.fadeDuration = 0.09f;
            button.colors = colors;
        }

        /// <summary>Action in a panel. Optional icon uses the same ink as its label.</summary>
        internal static Button Action(Transform parent, string name, float x, float y, float w, float h, string value,
            UnityAction click, string icon = null, bool primary = false, bool danger = false, int size = 23)
        {
            // A bright fill identifies the action that advances the player.
            Color fill = primary ? Gold : danger ? new Color32(108, 45, 47, 255) : Tile;
            // Keep the previous hierarchy names for input and UI tests.
            Image surface = HudBuild.Image(parent, name, Top, new Vector2(x, -y), new Vector2(w, h), fill);
            surface.raycastTarget = true;
            // Native uGUI button retains navigation and submit support.
            Button button = surface.gameObject.AddComponent<Button>();
            button.targetGraphic = surface;
            Style(button);
            button.onClick.AddListener(click);
            // Foreground matches the active surface.
            Color ink = primary ? Ink : Light;
            // Icons sit in a fixed gutter on larger buttons.
            float pad = icon == null ? 0 : 64;
            if (icon != null) Art(surface.transform, icon, 20, (h - 28) / 2, 28, 28, primary ? Ink : danger ? Coral : Gold);
            Label(surface.transform, value, pad + 6, 1, w - pad - 12, h - 2, size, ink, icon == null ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
            Box(surface.transform, 0, 0, w, 1, primary ? Light : Line);
            return button;
        }

        /// <summary>Cycling control with right chevron and a separate mutable label.</summary>
        internal static Button Choice(Transform parent, string name, float x, float y, float w, float h, UnityAction click)
        {
            // The arrow is an image so text lookups find only the current value.
            Button button = Action(parent, name, x, y, w, h, "", click, size: 21);
            // Inset the value to clear the arrow.
            Text label = button.GetComponentInChildren<Text>(true);
            label.alignment = TextAnchor.MiddleLeft;
            label.rectTransform.anchoredPosition = new Vector2(16, -1);
            label.rectTransform.sizeDelta = new Vector2(w - 51, h - 2);
            Art(button.transform, "Arrow", w - 31, (h - 16) / 2, 16, 16, Soft);
            return button;
        }

        /// <summary>Shared frame for setup and archive, centred in the safe area.</summary>
        internal static RectTransform Page(Transform parent, string name, string heading, string symbol)
        {
            // The scrim and panel have one parent for visibility toggling.
            RectTransform page = HudBuild.Rect(parent, name, Vector2.one * 0.5f, Vector2.zero, new Vector2(1600, 900));
            // Cover the entire viewport behind the frame even at ultrawide aspect ratios.
            RectTransform shade = Layer(page, "Shade", new Color32(4, 12, 25, 165));
            shade.sizeDelta = new Vector2(10000, 10000);
            Box(page, 0, 0, 1600, 900, new Color32(9, 23, 41, 243));
            Box(page, 0, 0, 1600, 2, Line);
            Box(page, 0, 0, 190, 4, Gold);
            Art(page, symbol, 46, 44, 48, 48, Gold);
            Label(page, heading, 116, 24, 900, 84, 55, Light);
            Art(page, "Solstice", 1294, 45, 258, 45, Color.white);
            Box(page, 48, 129, 1504, 1, Line);
            Box(page, 48, 780, 1504, 1, Line);
            page.gameObject.SetActive(false);
            return page;
        }

        /// <summary>Centre a match overlay over a full-canvas pointer blocker.</summary>
        internal static RectTransform Modal(Transform parent, string name, float w, float h)
        {
            // The plate and the dimmer open and close as one object.
            RectTransform panel = HudBuild.Rect(parent, name, Vector2.one * 0.5f, Vector2.zero, new Vector2(w, h));
            Layer(panel, "Shade", new Color32(4, 12, 25, 155)).sizeDelta = new Vector2(10000, 10000);
            Box(panel, 0, 0, w, h, new Color32(10, 24, 43, 250));
            Box(panel, 0, 0, w, 2, Line);
            Box(panel, w / 2 - 64, 0, 128, 4, Gold);
            return panel;
        }
    }
}
