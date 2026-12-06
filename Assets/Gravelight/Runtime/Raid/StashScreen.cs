using System;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Raid
{
    /// <summary>How one class, skill or perk button looks.</summary>
    public struct ChoiceView
    {
        public string Title;
        public string Detail;
        public bool Selected;
        public bool Available;
    }

    /// <summary>Everything the stash screen shows.</summary>
    public struct StashView
    {
        public string Contents;
        public ChoiceView[] Classes;
        public string ClassSummary;
        public string SkillHeader;
        public ChoiceView[] Skills;
        public string PerkHeader;
        public ChoiceView[] Perks;
        public string LoadoutLine;
        public bool CanStart;
    }

    /// <summary>
    /// The character screen's buttons (display only; it was the whole stash screen before the main menu had tabs): it raises click events and the raid session
    /// decides what changes, then calls <see cref="Show"/> again. Mouse, keyboard and gamepad
    /// (through the EventSystem) all work.
    /// </summary>
    public sealed class StashScreen
    {
        private static readonly Color SelectedColor = new Color(0.72f, 0.55f, 0.18f, 1f);
        private static readonly Color AvailableColor = new Color(0.17f, 0.17f, 0.21f, 1f);
        private static readonly Color UnavailableColor = new Color(0.09f, 0.09f, 0.11f, 1f);
        private const int Columns = 5;
        // The skill and perk rows sit right of centre, leaving the left column for the stash contents.
        private const float GridCentre = 0f;

        private readonly Text _contents;
        private readonly Button[] _classes = new Button[4];
        private readonly Text[] _classLabels = new Text[4];
        private readonly Text _summary;
        private readonly Text _skillHeader;
        private readonly Button[] _skills = new Button[Columns];
        private readonly Text[] _skillLabels = new Text[Columns];
        private readonly Text _perkHeader;
        private readonly Button[] _perks = new Button[Columns];
        private readonly Text[] _perkLabels = new Text[Columns];
        private readonly Text _loadout;
        private readonly Button _start;
        private readonly Text _startLabel;

        /// <summary>A class button was clicked (index into the roster).</summary>
        public event Action<int> ClassClicked;
        /// <summary>A skill button was clicked (index into the class kit).</summary>
        public event Action<int> SkillClicked;
        /// <summary>A perk button was clicked (index into the class kit).</summary>
        public event Action<int> PerkClicked;
        /// <summary>Start the raid.</summary>
        public event Action StartClicked;
        /// <summary>Reset the stash.</summary>
        public event Action ResetClicked;
        /// <summary>Open the shop.</summary>
        public event Action ShopClicked;

        private readonly Button _shop;
        private readonly Button _map;
        private readonly Text _mapLabel;
        private readonly Text _title;

        /// <summary>Travel to the other map.</summary>
        public event Action MapClicked;

        /// <summary>The start button (selected first for gamepad navigation).</summary>
        public Button StartButton => _start;

        /// <summary>Builds the buttons inside <paramref name="panel"/>.</summary>
        public StashScreen(RectTransform panel)
        {
            Vector2 c = new Vector2(0.5f, 0.5f);
            Text title = UiKit.MakeTitle(panel, "STASH", 425f);
            _title = title;

            _contents = UiKit.MakeText(panel, "Contents", 21, TextAnchor.UpperLeft, Color.white);
            // Left column, clear of the skill and perk rows (they start at x = -522 after the shift below).
            UiKit.Anchor(_contents.rectTransform, c, new Vector2(-805f, 330f), new Vector2(270f, 600f), new Vector2(0f, 1f));

            Header(panel, "CLASS", 340f);
            for (int i = 0; i < _classes.Length; i++)
            {
                int index = i;
                _classes[i] = UiKit.MakeButton(panel, "Class" + i, c, new Vector2(-360f + 240f * i, 285f), new Vector2(220f, 56f), 24, out _classLabels[i]);
                _classes[i].onClick.AddListener(() => ClassClicked?.Invoke(index));
            }
            _summary = UiKit.MakeText(panel, "Summary", 20, TextAnchor.MiddleCenter, UiSkin.Ivory);
            UiKit.Anchor(_summary.rectTransform, c, new Vector2(0f, 232f), new Vector2(1300f, 30f), c);

            _skillHeader = Header(panel, "SKILLS", 180f, GridCentre);
            for (int i = 0; i < Columns; i++)
            {
                int index = i;
                _skills[i] = UiKit.MakeButton(panel, "Skill" + i, c, new Vector2(-520f + 260f * i, 110f), new Vector2(245f, 100f), 21, out _skillLabels[i]);
                _skills[i].onClick.AddListener(() => SkillClicked?.Invoke(index));
            }

            _perkHeader = Header(panel, "PERKS", 25f, GridCentre);
            for (int i = 0; i < Columns; i++)
            {
                int index = i;
                _perks[i] = UiKit.MakeButton(panel, "Perk" + i, c, new Vector2(-520f + 260f * i, -45f), new Vector2(245f, 100f), 21, out _perkLabels[i]);
                _perks[i].onClick.AddListener(() => PerkClicked?.Invoke(index));
            }

            _loadout = UiKit.MakeText(panel, "Loadout", 22, TextAnchor.MiddleCenter, Color.white);
            UiKit.Anchor(_loadout.rectTransform, c, new Vector2(0f, -150f), new Vector2(1300f, 60f), c);

            _start = UiKit.MakeButton(panel, "Start", c, new Vector2(0f, -240f), new Vector2(360f, 66f), 30, out _startLabel);
            _start.onClick.AddListener(() => StartClicked?.Invoke());
            _shop = UiKit.MakeButton(panel, "Shop", c, new Vector2(330f, -240f), new Vector2(240f, 66f), 26, out Text shopLabel);
            _shop.GetComponent<Image>().color = new Color(0.55f, 0.42f, 0.12f);
            shopLabel.text = "Shop  [M]";
            _shop.onClick.AddListener(() => ShopClicked?.Invoke());
            _map = UiKit.MakeButton(panel, "Map", c, new Vector2(-350f, -240f), new Vector2(300f, 66f), 22, out _mapLabel);
            _map.GetComponent<Image>().color = AvailableColor;
            _map.onClick.AddListener(() => MapClicked?.Invoke());
            _map.gameObject.SetActive(false);
            Button reset = UiKit.MakeButton(panel, "Reset", c, new Vector2(0f, -322f), new Vector2(320f, 44f), 18, out Text resetLabel);
            reset.GetComponent<Image>().color = AvailableColor;
            resetLabel.text = "Reset the stash to the starter kit";
            reset.onClick.AddListener(() => ResetClicked?.Invoke());

            Text keys = UiKit.MakeText(panel, "Keys", 18, TextAnchor.MiddleCenter, UiSkin.Dim);
            keys.text = "Click to choose  ·  Keys: 1-4 class, Tab next screen  ·  Locked skills and perks are sold by the trader";
            UiKit.Anchor(keys.rectTransform, c, new Vector2(0f, -420f), new Vector2(1400f, 30f), c);

            // This screen is the main menu's Character tab: the map and the start button are in the
            // lobby, the stash's contents on the stash tab, the shop on the trader tab.
            title.text = "CHARACTER";
            UiKit.Anchor(title.rectTransform, c, new Vector2(0f, 425f), new Vector2(600f, 70f), c);
            title.fontSize = 52;
            foreach (Component gone in new Component[] { _contents, _start, _shop, _map, reset, _loadout })
                gone.gameObject.SetActive(false);
        }

        /// <summary>Shows where the raid will be and, when there is another map, the button to travel there.</summary>
        public void SetMap(string current, string next)
        {
            // The map is chosen in the lobby now; nothing to show here.
        }

        /// <summary>Shows or hides the shop button (hidden when there is no shop).</summary>
        public void SetShopVisible(bool visible) { }

        /// <summary>Updates every label and colour.</summary>
        public void Show(StashView v)
        {
            _contents.text = v.Contents;
            Fill(_classes, _classLabels, v.Classes, false);
            _summary.text = v.ClassSummary;
            _skillHeader.text = v.SkillHeader;
            Fill(_skills, _skillLabels, v.Skills, true);
            _perkHeader.text = v.PerkHeader;
            Fill(_perks, _perkLabels, v.Perks, true);
            _loadout.text = v.LoadoutLine;
            _start.interactable = v.CanStart;
            _start.GetComponent<Image>().color = v.CanStart ? new Color(0.2f, 0.45f, 0.25f) : UnavailableColor;
            _startLabel.text = v.CanStart ? "Start the raid" : "<color=#D23A2A>Not enough gear</color>";
        }

        private static void Fill(Button[] buttons, Text[] labels, ChoiceView[] views, bool withDetail)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                bool shown = views != null && i < views.Length;
                buttons[i].gameObject.SetActive(shown);
                if (!shown) continue;
                ChoiceView view = views[i];
                buttons[i].interactable = view.Available || view.Selected;
                buttons[i].GetComponent<Image>().color = view.Selected ? SelectedColor : view.Available ? AvailableColor : UnavailableColor;
                string colour = view.Available || view.Selected ? "#FFFFFF" : "#777777";
                labels[i].text = withDetail
                    ? $"<color={colour}><b>{view.Title}</b>\n<size=15>{view.Detail}</size></color>"
                    : $"<color={colour}>{view.Title}</color>";
            }
        }

        private static Text Header(RectTransform panel, string text, float y, float x = 0f)
        {
            Text t = UiKit.MakeText(panel, text + "Header", 24, TextAnchor.MiddleCenter, UiSkin.Brass);
            t.text = text;
            UiKit.Anchor(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(1000f, 32f), new Vector2(0.5f, 0.5f));
            return t;
        }
    }
}
