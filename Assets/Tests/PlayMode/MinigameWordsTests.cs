using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Loot;
using Gravelight.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// What can be read while a minigame is played on the thing itself, with the game's own display round it: no words lie on other words or on a
    /// bar, and all of them are on the screen, whatever its shape. Each kind of loot spot is a fixture of its own.
    /// </summary>
    [TestFixture(LootKind.TrappedChest)]
    [TestFixture(LootKind.HiddenMechanism)]
    [TestFixture(LootKind.RuneVault)]
    [TestFixture(LootKind.RitualSkulls)]
    [TestFixture(LootKind.Winch)]
    [TestFixture(LootKind.PuzzleBox)]
    [TestFixture(LootKind.AlchemistSeal)]
    [TestFixture(LootKind.CursedRelic)]
    [TestFixture(LootKind.Pickpocket)]
    public class MinigameWordsTests : LootWorkFixture
    {
        private const int High = 540;   // of the picture, pixels
        // So much words may be into each other: their boxes are a little larger than they are. As if the screen was 1080 pixels high.
        private const float Slack = 3f;
        private const string AMessage = "The catch is somewhere in the frame. Watch the flame.";
        // What is told in passing, and is gone after a moment: which ways out are open, and which room one has come into.
        private static readonly string[] Passing = { "Toast", "RoomName" };

        private readonly LootKind _kind;
        private RenderTexture _picture;

        public MinigameWordsTests(LootKind kind) => _kind = kind;

        protected override LootKind Kind => _kind;
        protected override PlayerClass Usually => _kind switch
        {
            LootKind.TrappedChest or LootKind.HiddenMechanism => PlayerClass.Ranger,
            LootKind.RitualSkulls or LootKind.AlchemistSeal => PlayerClass.Wizard,
            LootKind.Pickpocket => PlayerClass.Rogue,
            _ => PlayerClass.Fighter,
        };

        protected override void StandBefore()
        {
            if (Thing.Victim == null)
            {
                base.StandBefore();
                return;
            }
            Transform own = Thing.Victim.transform;
            Stand(own.position - own.forward * 1.3f, own.eulerAngles.y);
        }

        [TearDown]
        public void PutAway()
        {
            if (_picture == null) return;
            Eye.targetTexture = null;
            Object.Destroy(_picture);
        }

        // Everything is laid out as for such a screen.
        private void SeeOn(float shape)
        {
            _picture = new RenderTexture(Mathf.RoundToInt(High * shape), High, 24);
            Eye.targetTexture = _picture;
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                (canvas.renderMode, canvas.worldCamera, canvas.planeDistance) = (RenderMode.ScreenSpaceCamera, Eye, 1f);
            }
        }

        // Where it is on the screen, as if that was 1080 pixels high.
        private Rect Seen(RectTransform of)
        {
            var corners = new Vector3[4];
            of.GetWorldCorners(corners);
            var screen = (RectTransform)of.GetComponentInParent<Canvas>().rootCanvas.transform;
            Vector2 On(Vector3 corner) => (Vector2)screen.InverseTransformPoint(corner) / screen.rect.height * 1080f + new Vector2(540f * _picture.width / _picture.height, 540f);
            Vector2 low = On(corners[0]), high = On(corners[2]);
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        // The same of the words in it, which may be fewer than there is room for.
        private Rect Seen(Text text)
        {
            Rect all = Seen(text.rectTransform);
            float scale = all.width / Mathf.Max(1f, text.rectTransform.rect.width);
            var words = new Vector2(text.preferredWidth, text.preferredHeight) * scale;
            if (text.horizontalOverflow == HorizontalWrapMode.Wrap) words.x = Mathf.Min(words.x, all.width);
            string side = text.alignment.ToString();
            float across = side.EndsWith("Left") ? 0f : side.EndsWith("Right") ? 1f : 0.5f, up = side.StartsWith("Upper") ? 1f : side.StartsWith("Lower") ? 0f : 0.5f;
            return new Rect(Mathf.LerpUnclamped(all.xMin, all.xMax - words.x, across), Mathf.LerpUnclamped(all.yMin, all.yMax - words.y, up), words.x, words.y);
        }

        // All that can be read, and the bars that tell how the player is. A message may come at any time, so there has to be room for one.
        private List<(string what, Rect at)> Seen()
        {
            var all = new List<(string, Rect)>();
            foreach (Text text in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
            {
                if (Passing.Contains(text.name)) continue;
                if (text.name == "Message" && !text.enabled) text.text = AMessage;
                else if (!text.enabled || text.color.a <= 0.3f || string.IsNullOrWhiteSpace(text.text)) continue;
                all.Add(($"'{text.text}' ({text.name})", Seen(text)));
            }
            Transform hud = Object.FindFirstObjectByType<CombatHud>().transform.Find("HudCanvas");
            foreach (Transform bar in hud)
                if (bar.gameObject.activeInHierarchy && (bar.name.StartsWith("Health") || bar.name.StartsWith("Mana"))) all.Add((bar.name, Seen((RectTransform)bar)));
            return all;
        }

        [UnityTest]
        public IEnumerator WhatIsWritten_LiesOnNothingElse([Values(16f / 9f, 4f / 3f, 21f / 9f)] float shape)
        {
            yield return Begin();
            foreach (BanditAI enemy in new List<BanditAI>(BanditAI.Living)) if (enemy != Thing.Victim) enemy.gameObject.SetActive(false);
            foreach (string tool in new[] { "disarm_kit", "pry_bar", "reagents", "ritual_candles", "holy_water" }) Raid.Carry.Gear.Add(tool, 3);
            if (Thing.Clue != null) Thing.Clue.Read();
            SeeOn(shape);
            yield return Open();
            var wrong = new SortedSet<string>();
            for (int frame = 0; frame < 150 && Raid.LootHost.IsActive; frame++)
            {
                if (frame == 80) Mini.PressPrimary();
                yield return null;
                if (frame % 5 != 0) continue;
                List<(string what, Rect at)> all = Seen();
                for (int i = 0; i < all.Count; i++)
                {
                    Rect a = all[i].at;
                    if (a.xMin < 0f || a.yMin < 0f || a.xMax > 1080f * shape || a.yMax > 1080f) wrong.Add($"{all[i].what} is not on the screen");
                    for (int j = i + 1; j < all.Count; j++)
                    {
                        Rect b = all[j].at;
                        float across = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), up = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
                        if (across > Slack && up > Slack) wrong.Add($"{all[i].what} lies on {all[j].what}");
                    }
                }
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }
    }
}
