using System;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gravelight.Raid
{
    /// <summary>The words of the main menu, from the top.</summary>
    public enum HomeWord { Raid, Stash, Character, Merchants, Settings, Quit }

    /// <summary>What the main menu shows.</summary>
    public struct HomeView
    {
        /// <summary>The class that goes, and its weapon and skills in one line.</summary>
        public string ClassName, Kit;
        public int Gold;
        /// <summary>There are merchants to go to.</summary>
        public bool Merchants;
    }

    /// <summary>
    /// The first page of the game (display only): its name, the words that lead on, and under the figure of the chosen class the arrows
    /// that change it. It raises what was chosen; the raid session does it.
    /// </summary>
    public sealed class HomeScreen
    {
        /// <summary>Where on the page the figure stands, from its left.</summary>
        public const float FigureX = 1360f;
        private const float Left = 124f, First = 338f, Next = 468f, Apart = 74f;

        private readonly RectTransform _page;
        private readonly Button[] _words = new Button[Enum.GetValues(typeof(HomeWord)).Length];
        private readonly Text _class, _kit, _gold;
        private readonly RectTransform _before, _after;

        /// <summary>A word was chosen.</summary>
        public event Action<HomeWord> Chosen;
        /// <summary>The class before (-1) or after (+1) this one is wanted.</summary>
        public event Action<int> ClassStepped;

        /// <summary>The page.</summary>
        public RectTransform Panel => _page;

        /// <summary>The button of a word (for tests and for the first selection).</summary>
        public Button Word(HomeWord word) => _words[(int)word];

        /// <summary>Builds the page on <paramref name="canvas"/> (hidden).</summary>
        public HomeScreen(RectTransform canvas)
        {
            _page = MenuKit.MakePage(canvas, "HomePanel", out RectTransform on);
            MenuKit.Veil(_page, false, 0f, 0.25f, 0.16f, 0f, 0.78f, 0f, 0.96f, 0.72f);
            MenuKit.Veil(_page, true, 0f, 0.95f, 0.22f, 0.84f, 0.44f, 0.36f, 0.6f, 0f, 0.86f, 0f, 1f, 0.55f);

            MenuKit.OnPicture(MenuKit.Heading(on, "Title", "Gravelight", 112, MenuKit.Of(0xEADDBC), Left - 6f, 96f, 900f, TextAnchor.MiddleLeft, 10f));
            MenuKit.Rule(on, Left, 262f, 640f, MenuKit.Accent);
            for (int i = 0; i < _words.Length; i++)
            {
                var word = (HomeWord)i;
                bool first = i == 0;
                float y = first ? First : Next + (i - 1) * Apart, high = first ? 74f : 58f;
                _words[i] = MenuKit.WordButton(on, "Word" + word, word.ToString(), first ? 64 : 42, Left, y, 460f, high, TextAnchor.MiddleLeft, out Text label, 2f);
                MenuKit.OnPicture(label);
                _words[i].onClick.AddListener(() => Chosen?.Invoke(word));
                Text mark = MenuKit.OnPicture(MenuKit.Heading(on, "Mark", "\u203A", first ? 58 : 46, MenuKit.Accent, Left - 44f, y - 10f, 40f, TextAnchor.MiddleLeft, 0f));
                MenuKit.Place(mark.rectTransform, Left - 44f, y - 4f, 40f, high);
                mark.enabled = false;
                var touch = _words[i].GetComponent<MenuTouch>();
                (touch.Beside, touch.Selects) = (mark, true);
            }
            MenuKit.OnPicture(MenuKit.Words(on, "Goes", "Choose a place and go in", 21, MenuKit.Body, Left + 2f, First + 74f, 460f));

            // Up and down go through the words; left and right change the class, wherever the selection is.
            for (int i = 0; i < _words.Length; i++)
                _words[i].navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = _words[Mathf.Max(0, i - 1)], selectOnDown = _words[Mathf.Min(_words.Length - 1, i + 1)] };

            const float under = 952f, wide = 480f, arrow = 60f;
            _class = MenuKit.OnPicture(MenuKit.Heading(on, "ClassName", "", 46, MenuKit.Bright, FigureX - wide * 0.5f, under, wide, TextAnchor.MiddleCenter, 1f));
            _kit = MenuKit.OnPicture(MenuKit.Words(on, "Kit", "", 20, MenuKit.Of(0xD2C5A5), FigureX - 400f, under + 62f, 800f, TextAnchor.MiddleCenter));
            _before = Arrow(on, "ClassBefore", "\u2039", -1, under, arrow);
            _after = Arrow(on, "ClassAfter", "\u203A", 1, under, arrow);
            _gold = MenuKit.Money(on, "Gold", MenuKit.Width - 44f, 40f);
            MenuKit.Keys(on, "Keys", Left, 1012f, TextAnchor.MiddleLeft, "Enter", "open", "A", "", "D", "change class");
            _page.gameObject.SetActive(false);
        }

        private RectTransform Arrow(RectTransform on, string name, string sign, int step, float y, float size)
        {
            Button arrow = MenuKit.WordButton(on, name, sign, 46, FigureX, y, size, 69f, TextAnchor.MiddleCenter, out Text label, 0f);
            MenuKit.OnPicture(label);
            ColorBlock colours = arrow.colors;
            colours.normalColor = MenuKit.Accent;
            arrow.colors = colours;
            arrow.navigation = new Navigation { mode = Navigation.Mode.None };
            arrow.onClick.AddListener(() => ClassStepped?.Invoke(step));
            return (RectTransform)arrow.transform;
        }

        /// <summary>Shows the class that goes, the gold, and whether there are merchants.</summary>
        public void Show(HomeView view)
        {
            _class.text = view.ClassName;
            _kit.text = view.Kit;
            _gold.text = view.Gold.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            Word(HomeWord.Merchants).interactable = view.Merchants;
            float half = _class.preferredWidth * 0.5f + 34f;
            _before.anchoredPosition = new Vector2(FigureX - half - _before.sizeDelta.x * 0.5f, _before.anchoredPosition.y);
            _after.anchoredPosition = new Vector2(FigureX + half - _after.sizeDelta.x * 0.5f, _after.anchoredPosition.y);
        }

        /// <summary>Makes sure that one of the words is selected, so that keys and gamepads have somewhere to start from.</summary>
        public void KeepSelection()
        {
            EventSystem events = EventSystem.current;
            if (events != null && (events.currentSelectedGameObject == null || !events.currentSelectedGameObject.activeInHierarchy)) events.SetSelectedGameObject(_words[0].gameObject);
        }
    }
}
