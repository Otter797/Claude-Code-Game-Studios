using System.Collections.Generic;
using System.Globalization;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Raid
{
    /// <summary>What there is to know of a raid just now.</summary>
    public struct RaidView
    {
        /// <summary>What has been found: gold, and how many treasures.</summary>
        public int Gold, Treasures;
        /// <summary>What is shot or thrown ("arrows"); null when there is nothing to run out of.</summary>
        public string AmmoName;
        /// <summary>How many of them are left, and how many there can be (0 = no such number).</summary>
        public int AmmoLeft, AmmoMost;
        /// <summary>Whole seconds until the bells; below zero when none will ring.</summary>
        public int UntilBells;
        /// <summary>The bells have rung.</summary>
        public bool BellsRung;
    }

    /// <summary>What can be done with what the player looks at.</summary>
    public struct PromptView
    {
        /// <summary>The key that does it; null when it cannot be done.</summary>
        public string Key;
        /// <summary>What it does, and a smaller line under that.</summary>
        public string Text, Note;
    }

    /// <summary>
    /// What the screen shows of a raid (display only), each thing in its own corner: the time and the ways out at the upper right, what is
    /// carried at the lower right, the name of a room when it is entered at the upper left, and under the middle what can be done here and
    /// the raid's short messages. Of the fight itself <see cref="CombatHud"/> tells.
    /// <example><code>
    /// var screen = new RaidScreen(transform, hud.Margin);
    /// screen.SetWaysOut(new[] { "Chapel Door", "Crypt Tunnel" });
    /// screen.Show(view);                                          // every frame
    /// screen.Prompt(new PromptView { Key = "F", Text = "Read the note" });
    /// screen.Tick(Time.deltaTime, Time.unscaledDeltaTime);
    /// </code></example>
    /// </summary>
    public sealed class RaidScreen
    {
        // Seconds: how long the ways out stay bright at first, a room's name is read, and either takes to come and go.
        private const float WaysLitFor = 20f, RoomFor = 2.5f, RoomComes = 0.25f, RoomGoes = 0.8f, SaidGoes = 0.4f;
        // How bright the ways out are later on; under so many seconds the clock warns.
        private const float WaysDim = 0.5f;
        private const int ClockWarns = 60;
        // How wide what is in a corner may get, and how far down the middle of the clock is and the line under it.
        private const float BlockWide = 420f, RoomWide = 760f, ClockMiddle = 15f, RuleAt = 43f;
        // How far the dark behind what can be done here reaches beyond the words until it is gone.
        private const float ShadeReach = 28f;
        private static readonly Color Unit = MenuKit.Of(0xB9AB8A), Gilded = MenuKit.Of(0xD9AE55, 0.75f);

        private sealed class Tally
        {
            public Text Number, Unit;
            public int Shown = int.MinValue;
            public string UnitShown;
        }

        private readonly Canvas _canvas;
        private readonly RectTransform _root, _way, _carried, _prompt, _promptRow, _cap, _hold;
        private readonly Text _clock, _clockWords, _wayTitle, _room, _said, _promptText, _promptNote;
        private readonly CanvasGroup _ways;
        private readonly List<Text> _wayNames = new List<Text>();
        private readonly Tally _gold, _treasures, _ammo;
        private readonly Image _roomRule, _held, _promptShade;
        private float _waysLit, _roomTime, _saidTime;
        private int _clockShown = int.MinValue;
        private bool _rung;
        private PromptView _prompted;
        private bool _anyPrompt;

        /// <summary>Builds it under <paramref name="parent"/>, <paramref name="margin"/> from the edges of the screen (not seen yet).</summary>
        public RaidScreen(Transform parent, Vector2 margin)
        {
            const int above = 108;      // over the fight's display and its numbers, under the minigames
            _root = MenuKit.MakeCanvas(parent, "RaidScreen", above);
            _canvas = _root.GetComponent<Canvas>();
            _canvas.enabled = false;

            // The time, and under it the ways out.
            var corner = new Vector2(1f, 1f);
            _way = MenuKit.Empty(_root, "Way");
            UiKit.Anchor(_way, corner, -margin, new Vector2(BlockWide, 240f), corner);
            _clock = Plain(_way, "Clock", 27, MenuKit.Bright, 0f);
            _clockWords = Right(_way, "ClockWords", 19, Unit, 0f);
            foreach (Text line in new[] { _clock, _clockWords }) UiKit.Anchor(line.rectTransform, corner, new Vector2(0f, -ClockMiddle), new Vector2(BlockWide, 30f), new Vector2(1f, 0.5f));
            Image rule = MenuKit.Rule(_way, BlockWide, RuleAt, 250f, Gilded);
            rule.rectTransform.localScale = new Vector3(-1f, 1f, 1f);                       // it fades out to the left
            RectTransform ways = MenuKit.Empty(_way, "WaysOut");
            MenuKit.Place(ways, 0f, 52f, BlockWide, 180f);
            _ways = ways.gameObject.AddComponent<CanvasGroup>();
            _wayTitle = Right(ways, "WaysTitle", 17, Unit, 0f);

            // What is carried: gold at the foot, treasures over it, and over those what is shot.
            var foot = new Vector2(1f, 0f);
            _carried = MenuKit.Empty(_root, "Carried");
            UiKit.Anchor(_carried, foot, new Vector2(-margin.x, margin.y), new Vector2(BlockWide, 116f), foot);
            _gold = MakeTally("Gold", 25, MenuKit.Gold);
            _treasures = MakeTally("Treasures", 25, MenuKit.Bright);
            _ammo = MakeTally("Ammo", 34, MenuKit.Bright);

            // The room that was just entered, level with the time. Not in the middle: there the blade of a raised sword stands behind it.
            var left = new Vector2(0f, 1f);
            RectTransform room = MenuKit.Empty(_root, "Room");
            UiKit.Anchor(room, left, new Vector2(margin.x, -margin.y), new Vector2(RoomWide, 60f), left);
            _room = MenuKit.OnPicture(MenuKit.Heading(room, "RoomName", "", 34, MenuKit.Bright, 0f, 0f, 0f, TextAnchor.MiddleLeft, 3f));
            UiKit.Anchor(_room.rectTransform, left, Vector2.zero, new Vector2(RoomWide, 50f), new Vector2(0f, 0.5f));
            Raise(_room, Beside(_room, _clock));
            _roomRule = MenuKit.Rule(room, 0f, RuleAt, 330f, Gilded);
            _room.enabled = _roomRule.enabled = false;

            // Under the middle: what can be done here, how far leaving has come, and what is said.
            var middle = new Vector2(0.5f, 0.5f);
            _prompt = MenuKit.Empty(_root, "Prompt");
            UiKit.Anchor(_prompt, middle, new Vector2(0f, -52f), new Vector2(900f, 80f), new Vector2(0.5f, 1f));
            // A soft dark behind the words: on pale wood by a torch they were lost without it.
            _promptShade = UiKit.MakeImage(_prompt, "Shade", new Color(1f, 1f, 1f, 0.7f));
            _promptShade.sprite = MenuArt.Shadow;
            _promptShade.type = Image.Type.Sliced;
            _promptRow = MenuKit.Empty(_prompt, "Row");
            _cap = MenuKit.Key(_promptRow, "F", 0f, 5f);
            _promptText = MenuKit.OnPicture(MenuKit.Words(_promptRow, "Text", "", 25, MenuKit.Bright, 0f, 0f, 0f));
            _promptNote = MenuKit.OnPicture(MenuKit.Words(_prompt, "Note", "", 19, MenuKit.Body, 0f, 37f, 900f, TextAnchor.MiddleCenter));
            Image hold = UiKit.MakeImage(_prompt, "Hold", new Color(0f, 0f, 0f, 0.62f));
            _hold = hold.rectTransform;
            UiKit.Anchor(_hold, new Vector2(0.5f, 1f), new Vector2(0f, -74f), new Vector2(260f, 6f), new Vector2(0.5f, 1f));
            RectTransform inner = MenuKit.Empty(_hold, "Inner");
            UiKit.Stretch(inner);
            (inner.offsetMin, inner.offsetMax) = (Vector2.one, -Vector2.one);
            _held = UiKit.MakeImage(inner, "Held", MenuKit.Accent);
            UiKit.Stretch(_held.rectTransform);
            _prompt.gameObject.SetActive(false);
            _hold.gameObject.SetActive(false);

            _said = MenuKit.OnPicture(MenuKit.Lines(_root, "Toast", "", 26, MenuKit.Bright, 0f, 0f, 0f, 0f, TextAnchor.UpperCenter));
            UiKit.Anchor(_said.rectTransform, middle, new Vector2(0f, -152f), new Vector2(1000f, 120f), new Vector2(0.5f, 1f));
            _said.enabled = false;
        }

        /// <summary>It is on the screen.</summary>
        public bool Visible
        {
            get => _canvas.enabled;
            set => _canvas.enabled = value;
        }

        /// <summary>The words of all that is on it now, from the top (for tests).</summary>
        public string Words()
        {
            var all = new System.Text.StringBuilder();
            foreach (Text text in _root.GetComponentsInChildren<Text>())
                if (text.enabled && text.text.Length > 0) all.Append(text.text).Append('\n');
            return all.ToString();
        }

        // ---------- building it ----------

        private static Text Right(RectTransform on, string name, int size, Color colour, float y) =>
            MenuKit.OnPicture(MenuKit.Words(on, name, "", size, colour, 0f, y, BlockWide, TextAnchor.MiddleRight));

        private static Text Plain(RectTransform on, string name, int size, Color colour, float y)
        {
            Text made = Right(on, name, size, colour, y);
            made.font = UiSkin.PlainFont;
            return made;
        }

        private Tally MakeTally(string name, int size, Color colour) =>
            new Tally { Number = Plain(_carried, name, size, colour, 0f), Unit = Right(_carried, name + "Unit", 19, Unit, 0f) };

        // A number and what it counts, both ending at the right; its middle so far above the foot.
        private static void Set(Tally tally, bool shown, int number, int most, string unit, float up)
        {
            tally.Number.enabled = tally.Unit.enabled = shown;
            if (!shown || (tally.Shown == number && tally.UnitShown == unit)) return;
            (tally.Shown, tally.UnitShown) = (number, unit);
            tally.Unit.text = unit;
            tally.Number.text = most > 0 ? number + "/" + most : number.ToString("N0", CultureInfo.InvariantCulture);
            var foot = new Vector2(1f, 0f);
            const float line = 30f, gap = 8f;
            UiKit.Anchor(tally.Number.rectTransform, foot, new Vector2(-tally.Unit.preferredWidth - gap, up), new Vector2(BlockWide, line), new Vector2(1f, 0.5f));
            UiKit.Anchor(tally.Unit.rectTransform, foot, new Vector2(0f, Beside(tally.Unit, tally.Number)), new Vector2(BlockWide, line), new Vector2(1f, 0.5f));
        }

        // How high the middle of the words is that stand on one line with a number: they are in another font.
        private static float Beside(Text words, Text number) => number.rectTransform.anchoredPosition.y + MenuKit.Foot(words) - MenuKit.Foot(number);

        // ---------- what it shows ----------

        /// <summary>Tells which ways out are open, bright at first.</summary>
        public void SetWaysOut(IReadOnlyList<string> names)
        {
            const float first = 25f, apart = 29f;
            for (int i = _wayNames.Count; i < names.Count; i++)
                _wayNames.Add(MenuKit.OnPicture(MenuKit.Heading((RectTransform)_ways.transform, "WayOut", "", 21, MenuKit.Bright, 0f, first + i * apart, BlockWide, TextAnchor.MiddleRight)));
            for (int i = 0; i < _wayNames.Count; i++)
            {
                _wayNames[i].enabled = i < names.Count;
                if (i < names.Count) _wayNames[i].text = names[i];
            }
            _wayTitle.enabled = names.Count > 0;
            _wayTitle.text = names.Count == 1 ? "The only way out tonight" : "Ways out tonight";
            _waysLit = WaysLitFor;
        }

        /// <summary>Shows how the raid stands.</summary>
        public void Show(RaidView raid)
        {
            const float gold = 13f, treasures = 45f, ammo = 87f, ammoAlone = 52f;
            Set(_gold, true, raid.Gold, 0, "gold", gold);
            Set(_treasures, raid.Treasures > 0, raid.Treasures, 0, raid.Treasures == 1 ? "treasure" : "treasures", treasures);
            Set(_ammo, raid.AmmoName != null, raid.AmmoLeft, raid.AmmoMost, raid.AmmoName, ammo);
            if (raid.AmmoName != null)
            {
                float up = raid.Treasures > 0 ? ammo : ammoAlone;
                Raise(_ammo.Number, up);
                Raise(_ammo.Unit, Beside(_ammo.Unit, _ammo.Number));
                _ammo.Number.color = raid.AmmoLeft > 0 ? MenuKit.Bright : MenuKit.Warning;
            }

            int now = raid.BellsRung ? -2 : raid.UntilBells < 0 ? -1 : raid.UntilBells;
            if (now == _clockShown) return;
            _clockShown = now;
            _clock.enabled = now >= 0;
            _clockWords.text = now == -2 ? "The bells have rung" : now == -1 ? "" : "until the bells";
            if (now == -2 && !_rung) _waysLit = float.MaxValue;         // high time to leave: they are bright again
            _rung = now == -2;
            _clockWords.color = _rung ? MenuKit.Warning : Unit;
            _clockWords.fontSize = _rung ? 22 : 19;
            Raise(_clockWords, _clock.enabled ? Beside(_clockWords, _clock) : -ClockMiddle);
            if (now < 0) return;
            _clock.text = now / 60 + ":" + (now % 60).ToString("00");
            _clock.color = now <= ClockWarns ? MenuKit.Warning : MenuKit.Bright;
            _clock.rectTransform.anchoredPosition = new Vector2(-_clockWords.preferredWidth - 9f, _clock.rectTransform.anchoredPosition.y);
        }

        private static void Raise(Text text, float up) => text.rectTransform.anchoredPosition = new Vector2(text.rectTransform.anchoredPosition.x, up);

        /// <summary>Shows what can be done with what the player looks at; null for nothing.</summary>
        public void Prompt(PromptView? view)
        {
            bool any = view.HasValue;
            if (any != _anyPrompt) _prompt.gameObject.SetActive(_anyPrompt = any);
            if (!any) return;
            PromptView now = view.Value;
            if (now.Key == _prompted.Key && now.Text == _prompted.Text && now.Note == _prompted.Note) return;
            _prompted = now;
            bool can = now.Key != null;
            _cap.gameObject.SetActive(can);
            if (can) _cap.GetComponentInChildren<Text>().text = now.Key;
            _promptText.text = now.Text;
            _promptText.color = can ? MenuKit.Bright : MenuKit.Body;
            _promptNote.text = now.Note ?? "";
            _promptNote.color = can ? MenuKit.Body : MenuKit.WarningOnPicture;
            float before = can ? _cap.sizeDelta.x + 11f : 0f, wide = before + _promptText.preferredWidth;
            var top = new Vector2(0.5f, 1f);
            UiKit.Anchor(_promptRow, top, Vector2.zero, new Vector2(Mathf.Round(wide), 37f), top);
            MenuKit.Place(_promptText.rectTransform, before, 0f, wide - before, 37f);
            float words = Mathf.Max(wide, _promptNote.preferredWidth), lines = string.IsNullOrEmpty(now.Note) ? 37f : 63f;
            UiKit.Anchor(_promptShade.rectTransform, top, new Vector2(0f, ShadeReach), new Vector2(words + 2f * ShadeReach, lines + 2f * ShadeReach), top);
        }

        /// <summary>How far leaving has come, 0..1; 0 = nobody is leaving.</summary>
        public void Hold(float share)
        {
            if (_hold.gameObject.activeSelf != share > 0f) _hold.gameObject.SetActive(share > 0f);
            if (share > 0f) _held.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(share), 1f);
        }

        /// <summary>Shows the name of a room that was just entered.</summary>
        public void Enter(string room)
        {
            _room.text = room;
            _roomTime = RoomFor;
            _room.enabled = _roomRule.enabled = true;
            FadeRoom();
        }

        /// <summary>Takes the name of the room away at once.</summary>
        public void ForgetRoom() => _room.enabled = _roomRule.enabled = false;

        /// <summary>A short message, with the sums of gold in it in gold.</summary>
        public void Say(string text, float seconds)
        {
            _said.text = Gilt(text ?? "");
            _saidTime = seconds;
            _said.enabled = seconds > 0f && _said.text.Length > 0;
            Fade(_said, 1f);
        }

        /// <summary>Lets names and messages fade; a room's name waits while the world stands still.</summary>
        public void Tick(float dt, float real)
        {
            _waysLit = Mathf.Max(0f, _waysLit - dt);
            _ways.alpha = Mathf.MoveTowards(_ways.alpha, _waysLit > 0f ? 1f : WaysDim, dt * 0.5f);

            if (_room.enabled)
            {
                _roomTime -= dt;
                _room.enabled = _roomRule.enabled = _roomTime > 0f;
                FadeRoom();
            }
            if (_said.enabled)
            {
                _saidTime -= real;
                _said.enabled = _saidTime > 0f;
                Fade(_said, Mathf.Clamp01(_saidTime / SaidGoes));
            }
        }

        private void FadeRoom()
        {
            float seen = Mathf.Clamp01(_roomTime / RoomGoes) * Mathf.Clamp01((RoomFor - _roomTime) / RoomComes + 0.35f);
            Fade(_room, seen);
            Fade(_roomRule, seen);
        }

        // Not by its colour: words in a colour of their own would stay.
        private static void Fade(Graphic what, float seen) => what.canvasRenderer.SetAlpha(seen);

        // "+35 gold, silver goblet": the sum in the colour of gold.
        private static string Gilt(string text)
        {
            const string unit = " gold";
            int end = text.IndexOf(unit, System.StringComparison.Ordinal);
            if (end <= 0 || !char.IsDigit(text[end - 1])) return text;
            int from = end;
            while (from > 0 && (char.IsDigit(text[from - 1]) || text[from - 1] == '+')) from--;
            end += unit.Length;
            return $"{text.Substring(0, from)}<color={MenuKit.Tag(MenuKit.Gold)}>{text.Substring(from, end - from)}</color>{text.Substring(end)}";
        }
    }
}
