using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Loot
{
    /// <summary>Sounds a minigame can ask for; the audio system decides what each one is.</summary>
    public enum MinigameSound
    {
        /// <summary>A dial passing a number.</summary>
        DialTick,
        /// <summary>A dial landing on the number it wants.</summary>
        DialClick,
        /// <summary>A part of the lock set in place.</summary>
        Set,
        /// <summary>A mistake that undoes progress.</summary>
        Reset,
        /// <summary>A tight cord that is plucked.</summary>
        TautCord,
        /// <summary>A slack one.</summary>
        SlackCord,
        /// <summary>Shears go through a cord.</summary>
        Snip,
        /// <summary>A slow match catches fire.</summary>
        MatchLit,
        /// <summary>It burns: asked for again and again as long as it does.</summary>
        MatchBurns,
        /// <summary>The cover falls on a pot of powder.</summary>
        CoverFalls,
        /// <summary>The powder goes off.</summary>
        Bang,
        /// <summary>A heavy lid goes up.</summary>
        LidRises,
        /// <summary>A hand slides over something.</summary>
        HandSlides,
        /// <summary>A hand presses something that holds fast.</summary>
        PressSolid,
        /// <summary>Something that gives a little.</summary>
        PressGives,
        /// <summary>Something that is loose: iron rattles in it.</summary>
        PressLoose,
        /// <summary>A hidden catch springs.</summary>
        CatchSprings,
        /// <summary>A picture or a bookcase swings open.</summary>
        SwingsOpen,
        /// <summary>A heap of stones slides aside.</summary>
        StonesSlide,
        /// <summary>The first rune of a ward sounds, and so on: each has its own note.</summary>
        Rune1,
        Rune2,
        Rune3,
        Rune4,
        Rune5,
        Rune6,
        /// <summary>A ring of a ward breaks.</summary>
        WardBreaks,
        /// <summary>A ward flares up against who touched it wrongly.</summary>
        WardFlares,
        /// <summary>The first of the ritual skulls whispers, and so on: each has its own voice.</summary>
        Skull1,
        Skull2,
        Skull3,
        Skull4,
        /// <summary>A candle is set on one.</summary>
        CandleSet,
        /// <summary>It was the right one: its flame leaps up.</summary>
        FlameLeaps,
        /// <summary>It was not: its flame turns cold and goes out.</summary>
        FlameDies,
        /// <summary>A spoke of the winch lifts its catch: now.</summary>
        WinchTicks,
        /// <summary>The winch is hauled on by a spoke.</summary>
        WinchHauls,
        /// <summary>Its spokes tear out of the hands, and the gate drops.</summary>
        WinchSlips,
        /// <summary>The gate is all the way up.</summary>
        GateUp,
        /// <summary>A ring of the puzzle box is pushed round by a sign, and clicks home.</summary>
        BoxTurns,
        /// <summary>One of its suns has come to the mark.</summary>
        BoxSun,
        /// <summary>Its lid springs open.</summary>
        BoxOpens,
        /// <summary>A jar is taken from the alchemist's table, or set down on it.</summary>
        JarTaken,
        /// <summary>It is poured out over the dish.</summary>
        JarPours,
        /// <summary>The seal takes in what was poured: a sign lights up in it.</summary>
        SealDrinks,
        /// <summary>The right mixture catches fire, and the seal burns out.</summary>
        SealBreaks,
        /// <summary>A wrong one boils over in a poisonous fume.</summary>
        SealFumes,
        /// <summary>Holy water runs over a cursed thing.</summary>
        RelicHisses,
        /// <summary>It wakes in the hands that take it.</summary>
        RelicWakes,
        /// <summary>One beat of its heart.</summary>
        RelicBeats,
        /// <summary>It tears itself out of the upright.</summary>
        RelicWrithes,
        /// <summary>The curse lets go of it.</summary>
        RelicYields,
        /// <summary>It is let go, and falls back on its altar.</summary>
        RelicFalls,
        /// <summary>The coins in a sleeper's purse, as it turns at the end of its swing.</summary>
        PurseSwings,
        /// <summary>The sleeper draws a breath, and lets it go.</summary>
        SleeperBreathes,
        /// <summary>A hand closes on the purse.</summary>
        PurseCaught,
        /// <summary>Its cord is cut.</summary>
        PurseCut,
        /// <summary>The hand closes on nothing, and the sleeper starts.</summary>
        PurseMissed,
    }

    /// <summary>
    /// The shared loot minigame panel (display only): a title, a help line, a rich-text body, an
    /// optional track with a marker and a window, an optional progress bar and a flash message.
    /// Each minigame fills it every frame. A minigame with its own picture (the strongbox's dial) asks
    /// for the <see cref="UseStage"/> instead: a full-screen area behind the help line. One that is played on the thing itself, in
    /// the world, leaves it in view (<see cref="UseWorld"/>).
    /// </summary>
    public sealed class MinigameView
    {
        private readonly RectTransform _panel;
        private readonly Vector2 _home;
        private readonly Text _title;
        private readonly RectTransform _help;
        private readonly Text _body;
        private readonly RectTransform _track;
        private readonly RectTransform _window;
        private readonly RectTransform _marker;
        private readonly Image _progressFill;
        private readonly GameObject _progressRoot;
        private readonly Text _message;
        private float _messageTimer;
        private readonly RectTransform _stage;
        private readonly Image _panelImage;

        /// <summary>Raised when a minigame asks for a sound.</summary>
        public event System.Action<MinigameSound> SoundRequested;
        private const float TrackWidth = 640f, HelpWide = 760f;
        // How high the screen is that all this is laid out for, pixels.
        private const float LaidOutFor = 1080f;

        /// <summary>Builds the (hidden) panel under <paramref name="root"/>.</summary>
        public MinigameView(RectTransform root)
        {
            var stage = new GameObject("LootStage", typeof(RectTransform));
            stage.transform.SetParent(root, false);
            _stage = (RectTransform)stage.transform;
            UiKit.Stretch(_stage);
            stage.SetActive(false);

            Image panel = UiKit.MakeImage(root, "LootPanel", new Color(0.05f, 0.05f, 0.07f, 0.86f));
            _panelImage = panel;
            _panel = panel.rectTransform;
            _home = new Vector2(0f, -150f);
            UiKit.Anchor(_panel, new Vector2(0.5f, 0.5f), _home, new Vector2(780f, 380f), new Vector2(0.5f, 0.5f));

            _title = UiKit.MakeText(_panel, "Title", 30, TextAnchor.MiddleCenter, Color.white);
            UiKit.Anchor(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(740f, 40f), new Vector2(0.5f, 0.5f));

            _body = UiKit.MakeText(_panel, "Body", 22, TextAnchor.UpperCenter, Color.white);
            UiKit.Anchor(_body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(740f, 190f), new Vector2(0.5f, 1f));

            Image track = UiKit.MakeImage(_panel, "Track", new Color(0.2f, 0.2f, 0.22f, 1f));
            _track = track.rectTransform;
            UiKit.Anchor(_track, new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(TrackWidth, 14f), new Vector2(0.5f, 0.5f));
            Image window = UiKit.MakeImage(_track, "Window", new Color(0.3f, 0.75f, 0.4f, 0.9f));
            _window = window.rectTransform;
            UiKit.Anchor(_window, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 14f), new Vector2(0.5f, 0.5f));
            Image marker = UiKit.MakeImage(_track, "Marker", new Color(0.95f, 0.95f, 1f));
            _marker = marker.rectTransform;
            UiKit.Anchor(_marker, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8f, 40f), new Vector2(0.5f, 0.5f));

            Image fill = UiKit.MakeBar(_panel, "Progress", new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(TrackWidth, 14f), new Color(0.95f, 0.75f, 0.3f));
            _progressFill = fill;
            _progressRoot = fill.transform.parent.gameObject;

            _help = MenuKit.Empty(_panel, "Help");
            UiKit.Anchor(_help, new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(HelpWide, 30f), new Vector2(0.5f, 0.5f));

            _message = UiKit.MakeText(_panel, "Message", 24, TextAnchor.MiddleCenter, new Color(1f, 0.65f, 0.4f));
            UiKit.Anchor(_message.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 26f), new Vector2(760f, 30f), new Vector2(0.5f, 0f));
            _message.enabled = false;
            _panel.gameObject.SetActive(false);
        }

        /// <summary>Shows or hides the panel.</summary>
        public void SetVisible(bool visible)
        {
            _panel.gameObject.SetActive(visible);
            if (!visible)
            {
                _messageTimer = 0f;
                ClearStage();
            }
        }

        /// <summary>
        /// Switches to a minigame's own full-screen picture: hides the panel's box, title and body
        /// (the help line and flash message stay) and returns the empty area to build in. It is
        /// cleared when the minigame closes.
        /// </summary>
        public RectTransform UseStage()
        {
            _stage.gameObject.SetActive(true);
            _panelImage.enabled = false;
            _title.enabled = false;
            _body.enabled = false;
            _message.rectTransform.anchoredPosition = new Vector2(0f, -392f);   // under the picture and the help line
            return _stage;
        }

        /// <summary>
        /// Leaves the world in view for a minigame that is played in it: nothing of the panel stays but the help line and the flash message,
        /// at the foot of the screen. Returns the empty screen before the world, for what is written beside things.
        /// </summary>
        public RectTransform UseWorld()
        {
            RectTransform screen = UseStage();
            // The panel is in the middle of the screen, however high that is; these two are at its foot.
            float lower = (screen.rect.height - LaidOutFor) * 0.5f;
            _help.anchoredPosition = new Vector2(0f, -164f - lower);
            _message.rectTransform.anchoredPosition = new Vector2(0f, -516f - lower);
            return screen;
        }

        // So far from the sides of the screen stays what is written beside a thing.
        private const float FromTheSides = 24f;

        /// <summary>
        /// Puts a text of that screen (see <see cref="UseWorld"/>) beside a place in the world, as <paramref name="eye"/> sees it. Where the
        /// place is near a side of the screen the text moves inward, so that all of it can be read.
        /// </summary>
        /// <param name="pivot">Which point of the text lies there, 0..1: (0, 0) = its lower left corner.</param>
        /// <param name="wide">How wide it may get before it goes on in the next line. 0 = it stays in one.</param>
        public static void WriteAt(Text text, Camera eye, Vector3 place, Vector2 pivot, float wide = 0f)
        {
            Vector3 seen = eye.WorldToScreenPoint(place);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)text.transform.parent, seen, text.canvas.worldCamera, out Vector2 there)) return;
            text.horizontalOverflow = wide > 0f ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            float box = wide > 0f ? wide : text.preferredWidth, words = Mathf.Min(box, text.preferredWidth);
            // The words stand in the middle of a box that is wider than they are.
            float left = there.x + (0.5f - pivot.x) * box - words * 0.5f, right = left + words;
            Rect screen = ((RectTransform)text.transform.parent).rect;
            there.x += Mathf.Max(0f, screen.xMin + FromTheSides - left) - Mathf.Max(0f, right - (screen.xMax - FromTheSides));
            UiKit.Anchor(text.rectTransform, new Vector2(0.5f, 0.5f), there, new Vector2(box, text.preferredHeight), pivot);
        }

        /// <summary>Asks for a sound (played by the audio system, if any is listening).</summary>
        public void Sound(MinigameSound sound) => SoundRequested?.Invoke(sound);

        private void ClearStage()
        {
            for (int i = _stage.childCount - 1; i >= 0; i--) Object.Destroy(_stage.GetChild(i).gameObject);
            _stage.gameObject.SetActive(false);
            _panelImage.enabled = true;
            _title.enabled = true;
            _body.enabled = true;
            _message.rectTransform.anchoredPosition = new Vector2(0f, 26f);
            _help.anchoredPosition = new Vector2(0f, 26f);
        }

        /// <summary>Clears the optional parts before a minigame draws.</summary>
        public void Begin(string title, string help)
        {
            ClearStage();
            _title.text = title;
            ShowKeys(help);
            _body.text = "";
            _track.gameObject.SetActive(false);
            _progressRoot.SetActive(false);
            _panel.anchoredPosition = _home;
        }

        // "Mouse: turn the dial   LMB: set the number": each key in a frame of its own, and beside it what it does.
        private void ShowKeys(string help)
        {
            for (int i = _help.childCount - 1; i >= 0; i--) Object.Destroy(_help.GetChild(i).gameObject);
            var pairs = new System.Collections.Generic.List<string>();
            foreach (string part in help.Split(new[] { "   " }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                int end = part.IndexOf(": ", System.StringComparison.Ordinal);
                pairs.Add(end < 0 ? "" : KeyName(part.Substring(0, end).Trim()));
                pairs.Add(end < 0 ? part.Trim() : part.Substring(end + 2).Trim());
            }
            MenuKit.KeysOnPicture(MenuKit.Keys(_help, "Keys", HelpWide * 0.5f, 0f, TextAnchor.MiddleCenter, pairs.ToArray()));
        }

        private static string KeyName(string key) => key == "LMB" ? "Click" : key == "RMB" ? "Right click" : key;

        /// <summary>Hides the track and progress bar until the minigame draws them this frame.</summary>
        public void ClearFrame()
        {
            _track.gameObject.SetActive(false);
            _progressRoot.SetActive(false);
        }

        /// <summary>The body text (rich text).</summary>
        public void Body(string text) => _body.text = text;

        /// <summary>Shows the track with the marker at <paramref name="marker"/> (0-1) and a window.</summary>
        public void Track(float marker, float windowCentre, float windowWidth, Color windowColor)
        {
            _track.gameObject.SetActive(true);
            _marker.anchoredPosition = new Vector2((Mathf.Clamp01(marker) - 0.5f) * TrackWidth, 0f);
            _window.anchoredPosition = new Vector2((Mathf.Clamp01(windowCentre) - 0.5f) * TrackWidth, 0f);
            _window.sizeDelta = new Vector2(Mathf.Max(4f, windowWidth * TrackWidth), 14f);
            _window.GetComponent<Image>().color = windowColor;
        }

        /// <summary>Shows the progress bar at <paramref name="value"/> (0-1).</summary>
        public void Progress(float value, Color color)
        {
            _progressRoot.SetActive(true);
            _progressFill.color = color;
            UiKit.SetFill(_progressFill, value);
        }

        /// <summary>Flashes a message above the panel.</summary>
        public void Flash(string text, float seconds = 1.4f)
        {
            _message.text = text;
            _messageTimer = seconds;
        }

        /// <summary>Shakes the panel (strain, a trap firing).</summary>
        public void Shake(float pixels) => _panel.anchoredPosition = _home + Random.insideUnitCircle * pixels;

        /// <summary>Advances the flash timer.</summary>
        public void Tick(float deltaTime)
        {
            _messageTimer -= deltaTime;
            _message.enabled = _messageTimer > 0f;
        }
    }
}
