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
        /// <summary>The UI font (see <see cref="UiSkin.Font"/>).</summary>
        public static Font DefaultFont => UiSkin.Font;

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
            text.font = UiSkin.FontFor(size);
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

        /// <summary>A point <paramref name="position"/> from the middle of <paramref name="parent"/>, to hang pictures on: turned, they go round it.</summary>
        public static RectTransform MakePivot(RectTransform parent, string name, Vector2 position)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            var middle = new Vector2(0.5f, 0.5f);
            Anchor(rt, middle, position, Vector2.zero, middle);
            return rt;
        }

        /// <summary>Shows <paramref name="sprite"/> at <paramref name="place"/>, measured from the middle of <paramref name="parent"/>. Without one its place is dark.</summary>
        public static Image MakePicture(RectTransform parent, string name, Sprite sprite, Rect place)
        {
            Image image = MakeImage(parent, name, sprite != null ? Color.white : new Color(0.05f, 0.04f, 0.03f, 1f));
            image.sprite = sprite;
            var middle = new Vector2(0.5f, 0.5f);
            Anchor(image.rectTransform, middle, place.center, place.size, middle);
            return image;
        }

        /// <summary>
        /// Shows <paramref name="sprite"/> at <paramref name="place"/> as something that is lit close by in the dark: from
        /// <paramref name="fades"/> off its edges it fades out, and the world behind it is dark there, so that it does not show through.
        /// </summary>
        public static Image MakeCloseUp(RectTransform parent, string name, Sprite sprite, Rect place, float fades)
        {
            const float beyond = 90f, dark = 0.92f;
            Image night = MakePicture(parent, name + "Night", null, new Rect(place.x - beyond, place.y - beyond, place.width + 2f * beyond, place.height + 2f * beyond));
            night.color = new Color(0f, 0f, 0f, dark);
            night.gameObject.AddComponent<FadedEdges>().Over = beyond + fades;
            Image picture = MakePicture(parent, name, sprite, place);
            picture.gameObject.AddComponent<FadedEdges>().Over = fades;
            return picture;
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
            Image bg = UiSkin.Apply(MakeImage(parent, name + "Bar", Color.white), UiSkin.Trough);
            Anchor(bg.rectTransform, anchor, position, size, new Vector2(0.5f, 0.5f));
            Image f = MakeImage(bg.rectTransform, name + "Fill", fill);
            f.sprite = UiSkin.Fill;
            RectTransform rt = f.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(3f, 3f);
            rt.offsetMax = new Vector2(-3f, -3f);
            return f;
        }

        /// <summary>
        /// A clickable button with a label (rich text allowed). Gamepad and keyboard navigation work
        /// through the EventSystem. Its art suits its shape (<see cref="UiSkin.ButtonFor"/>); the carved
        /// bar is scaled to the button's height, so its metal points keep their shape.
        /// </summary>
        public static Button MakeButton(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size,
            int fontSize, out Text label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = Color.white;
            image.raycastTarget = true;
            UiSkin.Apply(image, UiSkin.ButtonFor(size));
            bool bar = image.sprite == FlareArt.Bar && image.sprite != null;
            float inset = 8f;
            if (bar)
            {
                image.pixelsPerUnitMultiplier = FlareArt.BarHeight / Mathf.Max(1f, size.y);
                inset = FlareArt.BarCap * size.y / FlareArt.BarHeight * 0.7f;   // keep the label off the points
            }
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
            label = MakeText((RectTransform)go.transform, "Label", fontSize, TextAnchor.MiddleCenter, UiSkin.Ivory);
            var rt = label.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, 4f);
            rt.offsetMax = new Vector2(-inset, -4f);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            return button;
        }

        /// <summary>A full-screen oak backdrop that blocks clicks: the floor of a menu screen.</summary>
        public static Image MakeBackdrop(RectTransform parent, string name)
        {
            Image bg = MakeImage(parent, name, Color.white);
            bg.sprite = UiSkin.Backdrop;
            Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            return bg;
        }

        /// <summary>A screen title in ivory with a brass rule under it.</summary>
        public static Text MakeTitle(RectTransform parent, string text, float y, int size = 52)
        {
            Text title = MakeText(parent, "Title", size, TextAnchor.MiddleCenter, UiSkin.Ivory);
            title.text = text;
            Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(1400f, 70f), new Vector2(0.5f, 0.5f));
            UiSkin.Rule(parent, new Vector2(0f, y - size * 0.72f), 560f);
            return title;
        }

        /// <summary>Sets a bar fill from 0 to 1.</summary>
        public static void SetFill(Image fill, float normalized) =>
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(normalized), 1f);
    }
}
