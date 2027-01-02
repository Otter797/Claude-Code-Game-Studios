using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gravelight.UI
{
    /// <summary>The colour of the tile that an item lies on: steel for gear, and for treasure by what it is worth.</summary>
    public enum TileLook { Steel, Grey, Green, Blue, Purple, Orange }

    /// <summary>
    /// Builds the menus: words, panels, buttons and key hints, all measured from the top left corner of a page of
    /// 1920 by 1080, to the right and down. Plain dark panels with thin lines, small capitals for headings.
    /// <example><code>
    /// RectTransform page = MenuKit.MakePage(MenuKit.MakeCanvas(transform, "HubCanvas", 120), "PackPanel", out RectTransform on);
    /// MenuKit.Panel(on, "Stash", 1062f, 92f, 800f, 956f);
    /// MenuKit.Heading(on, "Title", "Stash", 26, MenuKit.Bright, 1090f, 108f, 300f);
    /// </code></example>
    /// </summary>
    public static class MenuKit
    {
        /// <summary>The size of a page.</summary>
        public const float Width = 1920f, Height = 1080f;

        /// <summary>Titles, and whatever is chosen.</summary>
        public static readonly Color Bright = Of(0xF0E3C2);
        /// <summary>Headings over a part of a page.</summary>
        public static readonly Color Subhead = Of(0xD8C598);
        /// <summary>Running text.</summary>
        public static readonly Color Body = Of(0xC2B493);
        /// <summary>What can be chosen but is not.</summary>
        public static readonly Color Idle = Of(0xA0937A);
        /// <summary>Hints and notes.</summary>
        public static readonly Color Quiet = Of(0x8F846F);
        /// <summary>What cannot be had now.</summary>
        public static readonly Color Off = Of(0x5E574A);
        /// <summary>Sums of money.</summary>
        public static readonly Color Gold = Of(0xE6C36A);
        /// <summary>The line round what is chosen.</summary>
        public static readonly Color Accent = Of(0xD9AE55);
        /// <summary>What may cost the player something.</summary>
        public static readonly Color Warning = Of(0xD08A78);
        /// <summary>The same over the world, where it may stand on pale wood by a torch.</summary>
        public static readonly Color WarningOnPicture = Of(0xEDA896);
        /// <summary>The lines round panels, and round places and rows.</summary>
        public static readonly Color PanelLine = Of(0x3A3022), PlaceLine = Of(0x453B2A);
        /// <summary>The floor of a panel, and of a place or a row (as when the pointer is on it).</summary>
        public static readonly Color PanelFill = Of(0x0D0A08, 0.94f), PlaceFill = Of(0x0B0A09, 0.9f), RowFill = Of(0x2B2317, 0.97f);

        // How bright a button is while nothing is on it, for what it is with the pointer on it.
        private const float AtRest = 0.5f, GiltAtRest = 0.74f;

        /// <summary>Something in a menu was touched: false = the pointer came onto it, true = it was pressed. For its sound.</summary>
        public static event Action<bool> Touched;

        /// <summary>The colour 0xRRGGBB.</summary>
        public static Color Of(int rgb, float alpha = 1f) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);

        /// <summary>The same as <c>&lt;color&gt;</c> wants it: "#RRGGBB".</summary>
        public static string Tag(Color color) => "#" + ColorUtility.ToHtmlStringRGB(color);

        /// <summary>The colours of a tile: the light on it, its line, and the item's name in its description.</summary>
        public static void TileColours(TileLook look, out Color light, out Color line, out Color name)
        {
            switch (look)
            {
                case TileLook.Grey: (light, line, name) = (Of(0x36382F), Of(0x74776A), Of(0xD5D3C4)); break;
                case TileLook.Green: (light, line, name) = (Of(0x2A4420), Of(0x568442), Of(0x9CCB86)); break;
                case TileLook.Blue: (light, line, name) = (Of(0x1F3857), Of(0x4878AC), Of(0x8FBBE8)); break;
                case TileLook.Purple: (light, line, name) = (Of(0x402456), Of(0x8752B0), Of(0xC79CE8)); break;
                case TileLook.Orange: (light, line, name) = (Of(0x5A3810), Of(0xC4832F), Of(0xEDAE5C)); break;
                default: (light, line, name) = (Of(0x31343A), Of(0x5F6369), Of(0xE4DDCB)); break;
            }
        }

        /// <summary>The tile of a treasure worth <paramref name="gold"/>: grey below the first of <paramref name="tiers"/>, then green, blue, purple, orange.</summary>
        public static TileLook LookOf(int gold, int[] tiers)
        {
            int step = 0;
            if (tiers != null)
                foreach (int tier in tiers)
                    if (gold >= tier) step++;
            return (TileLook)Mathf.Clamp((int)TileLook.Grey + step, (int)TileLook.Grey, (int)TileLook.Orange);
        }

        // ---------- pages ----------

        /// <summary>A canvas on which the whole page is always seen, whatever the shape of the screen; its size is the page's or more.</summary>
        public static RectTransform MakeCanvas(Transform parent, string name, int sortingOrder)
        {
            RectTransform root = UiKit.MakeCanvas(parent, name, sortingOrder);
            root.GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            // Else the dark colours are rounded to a few steps, and a brown comes out green or red.
            root.GetComponent<Canvas>().vertexColorAlwaysGammaSpace = true;
            return root;
        }

        /// <summary>One page: it covers <paramref name="canvas"/>, and <paramref name="on"/> is its middle 1920 by 1080, on which it is laid out.</summary>
        public static RectTransform MakePage(RectTransform canvas, string name, out RectTransform on)
        {
            RectTransform page = Empty(canvas, name);
            UiKit.Stretch(page);
            on = Empty(page, "Page");
            var middle = new Vector2(0.5f, 0.5f);
            UiKit.Anchor(on, middle, Vector2.zero, new Vector2(Width, Height), middle);
            return page;
        }

        /// <summary>A veil over the whole of <paramref name="page"/>, under what is laid out on it (<see cref="MenuArt.Veil"/>).</summary>
        public static Image Veil(RectTransform page, bool across, params float[] stops)
        {
            Image veil = UiKit.MakeImage(page, "Veil", Color.white);
            veil.sprite = MenuArt.Veil(across, stops);
            UiKit.Stretch(veil.rectTransform);
            veil.transform.SetAsFirstSibling();
            return veil;
        }

        /// <summary>
        /// Puts a part at (<paramref name="x"/>, <paramref name="y"/>) from the top left corner of its parent, to the right and down. All
        /// four are rounded: thin lines are blurred between two pixels.
        /// </summary>
        public static void Place(RectTransform part, float x, float y, float width, float height)
        {
            var corner = new Vector2(0f, 1f);
            UiKit.Anchor(part, corner, new Vector2(Mathf.Round(x), -Mathf.Round(y)), new Vector2(Mathf.Round(width), Mathf.Round(height)), corner);
        }

        // ---------- words ----------

        /// <summary>A line of running text. <paramref name="y"/> is the top of the line, which is half as high again as the letters.</summary>
        public static Text Words(RectTransform parent, string name, string text, int size, Color color, float x, float y, float width, TextAnchor side = TextAnchor.MiddleLeft)
        {
            Text made = Empty(parent, name).gameObject.AddComponent<MenuText>();
            made.font = UiSkin.Font;
            made.fontSize = size;
            made.alignment = side;
            made.color = color;
            made.raycastTarget = false;
            made.supportRichText = true;
            made.horizontalOverflow = HorizontalWrapMode.Overflow;
            made.verticalOverflow = VerticalWrapMode.Overflow;
            made.text = text;
            Place(made.rectTransform, x, y, width, size * 1.5f);
            return made;
        }

        /// <summary>A heading in small capitals. <paramref name="spaced"/> sets its letters further apart.</summary>
        public static Text Heading(RectTransform parent, string name, string text, int size, Color color, float x, float y, float width, TextAnchor side = TextAnchor.MiddleLeft, float spaced = 1f)
        {
            Text made = Words(parent, name, text, size, color, x, y, width, side);
            made.font = UiSkin.HeadingFont;
            ((MenuText)made).Apart = spaced;
            return made;
        }

        /// <summary>Text of several lines, <paramref name="height"/> high, from its top.</summary>
        public static Text Lines(RectTransform parent, string name, string text, int size, Color color, float x, float y, float width, float height, TextAnchor side = TextAnchor.UpperLeft)
        {
            Text made = Words(parent, name, text, size, color, x, y, width, side);
            made.horizontalOverflow = HorizontalWrapMode.Wrap;
            made.lineSpacing = 1.08f;
            Place(made.rectTransform, x, y, width, height);
            return made;
        }

        /// <summary>Sets words off from a picture behind them. Returns the same words.</summary>
        public static Text OnPicture(Text words)
        {
            var under = words.gameObject.AddComponent<Shadow>();
            under.effectColor = new Color(0f, 0f, 0f, 0.95f);
            under.effectDistance = new Vector2(0f, -2f);
            var round = words.gameObject.AddComponent<Outline>();
            round.effectColor = new Color(0f, 0f, 0f, 0.35f);
            round.effectDistance = new Vector2(1.5f, -1.5f);
            return words;
        }

        /// <summary>
        /// How far under the middle of its box a line of <paramref name="text"/> stands. Two texts in different fonts, or of different sizes, stand
        /// on one line when the middle of the one is lower by as much as this is less.
        /// </summary>
        public static float Foot(Text text)
        {
            Font font = text.font;
            if (font == null) return 0f;
            if (!Feet.TryGetValue(font, out float share)) Feet[font] = share = FootOf(font);
            return share * text.fontSize;
        }

        private static readonly Dictionary<Font, float> Feet = new Dictionary<Font, float>();

        // As a share of the size of its letters. What a font tells of itself is not enough: some have a gap over each line that is kept
        // to themselves. So a letter is set, large, and looked at.
        private static float FootOf(Font font)
        {
            const int size = 100;
            const string letter = "n";
            var set = new TextGenerator();
            bool done = set.Populate(letter, new TextGenerationSettings
            {
                font = font, fontSize = size, color = Color.white, lineSpacing = 1f, scaleFactor = 1f, textAnchor = TextAnchor.MiddleCenter,
                generationExtents = Vector2.one * 2f * size, pivot = Vector2.one * 0.5f,
                horizontalOverflow = HorizontalWrapMode.Overflow, verticalOverflow = VerticalWrapMode.Overflow, generateOutOfBounds = true,
            });
            font.RequestCharactersInTexture(letter, size);
            if (!done || set.vertexCount < 4 || !font.GetCharacterInfo(letter[0], out CharacterInfo painted, size)) return 0f;
            const int lowerRight = 2;
            return (painted.minY - set.verts[lowerRight].position.y) / size;
        }

        /// <summary>A thin line that fades out to its right, or to both ends.</summary>
        public static Image Rule(RectTransform parent, float x, float y, float width, Color color, bool bothEnds = false)
        {
            Image rule = UiKit.MakeImage(parent, "Rule", color);
            rule.sprite = bothEnds ? UiSkin.RuleSprite : Fading;
            Place(rule.rectTransform, x, y, width, bothEnds ? 4f : 2f);
            return rule;
        }

        private static Sprite _fading;

        // White, fading out to the right.
        private static Sprite Fading => _fading != null ? _fading
            : _fading = UiSkin.Make(128, 1, 0, (x, y) => new Color(1f, 1f, 1f, Mathf.Pow(1f - x / 128f, 1.6f)));

        // ---------- panels and places ----------

        /// <summary>A dark panel with a thin line round it and a soft shadow under it.</summary>
        public static RectTransform Panel(RectTransform parent, string name, float x, float y, float width, float height)
        {
            RectTransform panel = Empty(parent, name);
            Place(panel, x, y, width, height);
            Image shadow = UiKit.MakeImage(panel, "Shadow", Color.white);
            shadow.sprite = MenuArt.Shadow;
            shadow.type = Image.Type.Sliced;
            shadow.fillCenter = false;
            const float beyond = MenuArt.ShadowReach, drop = 8f;
            Place(shadow.rectTransform, -beyond, -beyond + drop, width + 2f * beyond, height + 2f * beyond);
            Image fill = UiKit.MakeImage(panel, "Fill", PanelFill);
            UiKit.Stretch(fill.rectTransform);
            fill.raycastTarget = true;
            Line(panel, PanelLine);
            return panel;
        }

        /// <summary>A place for one thing: dark, with a thin line round it.</summary>
        public static Image MakePlace(RectTransform parent, string name, float x, float y, float width, float height)
        {
            Image place = UiKit.MakeImage(parent, name, PlaceFill);
            Place(place.rectTransform, x, y, width, height);
            Line(place.rectTransform, PlaceLine);
            return place;
        }

        /// <summary>The thin line round <paramref name="over"/>.</summary>
        public static Image Line(RectTransform over, Color color)
        {
            Image line = UiKit.MakeImage(over, "Line", color);
            line.sprite = MenuArt.Frame;
            line.type = Image.Type.Sliced;
            line.fillCenter = false;
            UiKit.Stretch(line.rectTransform);
            return line;
        }

        // ---------- buttons ----------

        /// <summary>The one gilt button of a page.</summary>
        public static Button GiltButton(RectTransform parent, string name, string text, int size, float x, float y, float width, float height, out Text label)
        {
            Image face = UiKit.MakeImage(parent, name, Color.white);
            face.sprite = MenuArt.Gilt;
            face.type = Image.Type.Sliced;
            Place(face.rectTransform, x, y, width, height);
            Button button = MakeButton(face, face, GiltAtRest);
            label = Label(face.rectTransform, text, size, Of(0xF6E7C0), 2f);
            return button;
        }

        /// <summary>A plain button or a row that can be chosen: dark, with a thin line round it (see <see cref="Mark"/>).</summary>
        public static Button PlainButton(RectTransform parent, string name, string text, int size, float x, float y, float width, float height, out Text label)
        {
            Image face = UiKit.MakeImage(parent, name, RowFill);
            Place(face.rectTransform, x, y, width, height);
            Line(face.rectTransform, PlaceLine);
            Button button = MakeButton(face, face, AtRest);
            label = Label(face.rectTransform, text, size, Of(0xDDCFAD), 1f);
            return button;
        }

        /// <summary>Makes a picture one that can be pressed and chosen (see <see cref="Mark"/>), with a thin line round it.</summary>
        public static Button CardButton(Image picture)
        {
            Line(picture.rectTransform, PlaceLine);
            return MakeButton(picture, picture, AtRest);
        }

        /// <summary>Words that can be pressed, brighter under the pointer.</summary>
        public static Button WordButton(RectTransform parent, string name, string text, int size, float x, float y, float width, float height, TextAnchor side, out Text label, float spaced = 1f)
        {
            // An unseen face takes the pointer, so that the gaps between the letters do too.
            Image face = UiKit.MakeImage(parent, name, new Color(0f, 0f, 0f, 0f));
            Place(face.rectTransform, x, y, width, height);
            label = Label(face.rectTransform, text, size, Color.white, spaced);
            label.alignment = side;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            Button button = MakeButton(face, label, 1f);
            SetWord(button, false);
            return button;
        }

        /// <summary>The colours of words that can be pressed: bright when <paramref name="chosen"/>, else quiet until the pointer is on them.</summary>
        public static void SetWord(Button word, bool chosen)
        {
            ColorBlock colours = word.colors;
            colours.normalColor = chosen ? Bright : Idle;
            colours.highlightedColor = colours.selectedColor = Bright;
            colours.pressedColor = Accent;
            colours.disabledColor = Off;
            word.colors = colours;
        }

        /// <summary>Shows a row or a card as chosen (a gilt line round it), as one that can be chosen, or as neither.</summary>
        public static void Mark(Button row, bool chosen, bool available)
        {
            row.interactable = available || chosen;
            Transform line = row.transform.Find("Line");
            if (line != null) line.GetComponent<Image>().color = chosen ? Accent : available ? PlaceLine : PanelLine;
            ColorBlock colours = row.colors;
            float rest = chosen ? 0.92f : AtRest;
            colours.normalColor = new Color(rest, rest, rest, 1f);
            row.colors = colours;
        }

        private static Button MakeButton(Image face, Graphic shows, float atRest)
        {
            face.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = shows;
            ColorBlock colours = button.colors;
            colours.normalColor = new Color(atRest, atRest, atRest, 1f);
            colours.highlightedColor = colours.selectedColor = Color.white;
            colours.pressedColor = new Color(0.62f, 0.62f, 0.62f, 1f);
            colours.disabledColor = new Color(0.32f, 0.32f, 0.32f, 1f);
            colours.fadeDuration = 0.12f;
            button.colors = colours;
            face.gameObject.AddComponent<MenuTouch>();
            return button;
        }

        private static Text Label(RectTransform on, string text, int size, Color color, float spaced)
        {
            Text label = Heading(on, "Label", text, size, color, 0f, 0f, 0f, TextAnchor.MiddleCenter, spaced);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            label.rectTransform.offsetMin = new Vector2(10f, 2f);
            label.rectTransform.offsetMax = new Vector2(-10f, -2f);
            return label;
        }

        // ---------- keys ----------

        /// <summary>
        /// A row of keys and what they do. <paramref name="x"/> is its left end, its middle or its right end, as <paramref name="side"/> says.
        /// </summary>
        /// <param name="pairs">A key, what it does, the next key, and so on. An empty key: only the words; empty words: the next key does the same.</param>
        public static RectTransform Keys(RectTransform parent, string name, float x, float y, TextAnchor side, params string[] pairs)
        {
            RectTransform row = Empty(parent, name);
            row.gameObject.AddComponent<KeyRow>().Build(x, y, side, pairs);
            return row;
        }

        /// <summary>Makes what a row of keys does easy to read over the world. Returns the same row.</summary>
        public static RectTransform KeysOnPicture(RectTransform keys)
        {
            foreach (Text word in keys.GetComponentsInChildren<Text>(true))
                if (word.name == "Does") OnPicture(word).color = Of(0xE2D4B1);
            return keys;
        }

        /// <summary>One key: its name in a small frame.</summary>
        public static RectTransform Key(RectTransform parent, string key, float x, float y)
        {
            Image cap = UiKit.MakeImage(parent, "Key", Of(0x1A1610));
            Text label = Words(cap.rectTransform, "Name", key, 15, Of(0xDCCEAA), 0f, 0f, 10f, TextAnchor.MiddleCenter);
            label.font = UiSkin.PlainFont;
            Place(cap.rectTransform, x, y + 2f, KeyWide(label), KeyHigh);
            UiKit.Stretch(label.rectTransform);
            Line(cap.rectTransform, Of(0x7B6A4A));
            return cap.rectTransform;
        }

        private const float KeyHigh = 25f;

        // How wide the frame round a key's name is: never narrower than high.
        internal static float KeyWide(Text name) => Mathf.Max(KeyHigh, name.preferredWidth + 15f);

        // ---------- the rest ----------

        /// <summary>A sum of money that ends <paramref name="right"/> from the left of its parent. Returns its number, to be set.</summary>
        public static Text Money(RectTransform parent, string name, float right, float y)
        {
            Text unit = OnPicture(Words(parent, name + "Unit", "gold", 18, Of(0xA79A7E), right - 40f, y + 5f, 40f, TextAnchor.MiddleRight));
            Text sum = OnPicture(Words(parent, name, "0", 24, Gold, right - 40f - 260f, y, 252f, TextAnchor.MiddleRight));
            sum.font = UiSkin.PlainFont;
            Place(unit.rectTransform, right - 40f, y + 1f, 40f, 36f);
            return sum;
        }

        /// <summary>A part of a page with nothing to see on it.</summary>
        public static RectTransform Empty(RectTransform parent, string name)
        {
            var part = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            part.SetParent(parent, false);
            return part;
        }

        internal static void Touch(bool pressed) => Touched?.Invoke(pressed);
    }

    /// <summary>Tells <see cref="MenuKit.Touched"/> when the pointer comes onto a button and when it is pressed, and shows what shows only meanwhile.</summary>
    public sealed class MenuTouch : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, IPointerClickHandler, ISubmitHandler
    {
        /// <summary>Seen only while the pointer is on the button or it is selected; null for none.</summary>
        public Graphic Beside;
        /// <summary>The pointer selects it as well, so that of a list only one is ever lit.</summary>
        public bool Selects;

        private bool Live => TryGetComponent(out Button button) && button.IsInteractable();

        /// <inheritdoc/>
        public void OnPointerEnter(PointerEventData e)
        {
            if (!Live) return;
            if (Selects && EventSystem.current != null && EventSystem.current.currentSelectedGameObject != gameObject) EventSystem.current.SetSelectedGameObject(gameObject);
            else MenuKit.Touch(false);
        }

        /// <summary>A button that was pressed does not stay lit once the pointer has left it.</summary>
        public void OnPointerExit(PointerEventData e)
        {
            if (!Selects && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <inheritdoc/>
        public void OnSelect(BaseEventData e)
        {
            if (Beside != null) Beside.enabled = true;
            if (Selects) MenuKit.Touch(false);
        }

        /// <inheritdoc/>
        public void OnDeselect(BaseEventData e)
        {
            if (Beside != null) Beside.enabled = false;
        }

        /// <inheritdoc/>
        public void OnPointerClick(PointerEventData e)
        {
            if (Live && e.button == PointerEventData.InputButton.Left) MenuKit.Touch(true);
        }

        /// <inheritdoc/>
        public void OnSubmit(BaseEventData e)
        {
            if (Live) MenuKit.Touch(true);
        }

        private void OnDisable()
        {
            if (Beside != null) Beside.enabled = false;
        }
    }

    /// <summary>
    /// Words on a menu. Titles in small capitals have their letters further apart, and all words begin on a whole pixel of the screen:
    /// between two of them they look bold and blurred beside others.
    /// </summary>
    public sealed class MenuText : Text
    {
        private float _apart;

        /// <summary>How much further apart than usual the letters stand, in the text's own units.</summary>
        public float Apart
        {
            get => _apart;
            set
            {
                _apart = value;
                SetVerticesDirty();
            }
        }

        /// <inheritdoc/>
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            base.OnPopulateMesh(mesh);
            const int corners = 4;
            int letters = mesh.currentVertCount / corners;
            Canvas on = canvas;
            if (letters == 0 || on == null) return;
            float pixels = Mathf.Max(0.01f, on.scaleFactor), apart = Mathf.Round(_apart * pixels) / pixels;
            int column = (int)alignment % 3;                        // 0 left, 1 middle, 2 right
            var corner = new UIVertex();
            mesh.PopulateUIVertex(ref corner, 0);
            Vector3 begins = corner.position + Vector3.left * ((letters - 1) * apart * column * 0.5f);
            Vector2 seen = RectTransformUtility.WorldToScreenPoint(on.renderMode == RenderMode.ScreenSpaceOverlay ? null : on.worldCamera, transform.TransformPoint(begins));
            Vector3 by = begins - corner.position + new Vector3(Mathf.Round(seen.x) - seen.x, Mathf.Round(seen.y) - seen.y) / pixels;
            for (int i = 0; i < letters * corners; i++)
            {
                mesh.PopulateUIVertex(ref corner, i);
                corner.position += by + Vector3.right * (i / corners * apart);
                mesh.SetUIVertex(corner, i);
            }
        }
    }
}
