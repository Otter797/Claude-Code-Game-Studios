using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.UI
{
    /// <summary>
    /// Small helpers for building greybox UGUI in code (screen-space overlay, 1920x1080 reference).
    /// Example: <c>var root = UiKit.MakeCanvas(transform, "RaidCanvas", 110);</c>
    /// </summary>
    public static class UiKit
    {
        /// <summary>The built-in UI font.</summary>
        public static Font DefaultFont => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        /// <summary>Creates a scaled screen-space overlay canvas and returns its root.</summary>
        public static RectTransform MakeCanvas(Transform parent, string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return (RectTransform)go.transform;
        }

        /// <summary>A solid-colour image that ignores raycasts.</summary>
        public static Image MakeImage(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A text label with overflow allowed and rich text on.</summary>
        public static Text MakeText(RectTransform parent, string name, int size, TextAnchor align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = DefaultFont;
            text.fontSize = size;
            text.alignment = align;
            text.color = color;
            text.raycastTarget = false;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }

        /// <summary>Places a rect at a single anchor point.</summary>
        public static void Anchor(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size, Vector2 pivot)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        /// <summary>Stretches a rect over its parent.</summary>
        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        /// <summary>A horizontal bar; returns the fill, whose width is set with <see cref="SetFill"/>.</summary>
        public static Image MakeBar(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color fill)
        {
            Image bg = MakeImage(parent, name + "Bar", new Color(0f, 0f, 0f, 0.65f));
            Anchor(bg.rectTransform, anchor, position, size, new Vector2(0.5f, 0.5f));
            Image f = MakeImage(bg.rectTransform, name + "Fill", fill);
            RectTransform rt = f.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(2f, 2f);
            rt.offsetMax = new Vector2(-2f, -2f);
            return f;
        }

        /// <summary>
        /// A clickable button with a label (rich text allowed). Gamepad and keyboard navigation work
        /// through the EventSystem.
        /// </summary>
        public static Button MakeButton(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size,
            int fontSize, out Text label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = Color.white;
            image.raycastTarget = true;
            Anchor((RectTransform)go.transform, anchor, position, size, new Vector2(0.5f, 0.5f));
            var button = go.GetComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 1f);
            colors.colorMultiplier = 1.2f;
            button.colors = colors;
            label = MakeText((RectTransform)go.transform, "Label", fontSize, TextAnchor.MiddleCenter, Color.white);
            var rt = label.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(8f, 4f);
            rt.offsetMax = new Vector2(-8f, -4f);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            return button;
        }

        /// <summary>Sets a bar fill from 0 to 1.</summary>
        public static void SetFill(Image fill, float normalized) =>
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(normalized), 1f);
    }
}
