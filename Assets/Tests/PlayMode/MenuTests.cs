using System.Collections;
using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Raid;
using Gravelight.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// The menus between raids: what their keys start, the figure that stands behind them, how things are moved about, and what is
    /// asked for twice. Built like the manor of <see cref="ShopAndRaidTests"/>, with a figure of a few boxes in it.
    /// </summary>
    public class MenuTests
    {
        private readonly List<Object> _owned = new List<Object>();
        private ArenaRefs _manor;
        private ArenaConfigs _configs;
        private ClassConfig _fighter;
        private Keyboard _keys;
        private InputSettings.EditorInputBehaviorInPlayMode _keysGoTo;
        private InputSettings.BackgroundBehavior _inBackground;

        [SetUp]
        public void SetUp()
        {
            _configs = new ArenaConfigs
            {
                Fighter = Own<FighterConfig>(), Longsword = Own<LongswordConfig>(), Bandit = Own<BanditConfig>(), Overwhelmed = Own<OverwhelmedConfig>(),
                Arena = Own<ArenaConfig>(), Hud = Own<HudConfig>(), Manor = Own<ManorConfig>(), Raid = Own<RaidConfig>(), Lockpick = Own<LockpickConfig>(),
                Roster = Own<ClassRoster>(), Loot = Own<LootConfig>(), Shop = Own<ShopConfig>(), FighterSkills = Own<FighterSkillsConfig>(), Perks = Own<PerkConfig>(),
            };
            _configs.Fighter.MaxHealth = 100000f;
            _configs.Bandit.DetectionRadius = 0.5f;
            _fighter = Own<ClassConfig>();
            _fighter.Class = PlayerClass.Fighter;
            _fighter.Weapon = _configs.Longsword;
            _fighter.WeaponItemId = "longsword";
            _fighter.DefaultSkills = new[] { SkillId.ShieldBash, SkillId.IronStance };
            _fighter.DefaultPerks = new[] { PerkId.ThickHide, PerkId.Relentless };
            _configs.Roster.Classes = new[] { _fighter };

            // Keys reach the game whether or not its window is in front (a test run has none).
            InputSettings input = InputSystem.settings;
            (_keysGoTo, _inBackground) = (input.editorInputBehaviorInPlayMode, input.backgroundBehavior);
            input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _keys = InputSystem.AddDevice<Keyboard>("MenuTestKeys");
        }

        [TearDown]
        public void TearDown()
        {
            InputSystem.RemoveDevice(_keys);
            InputSettings input = InputSystem.settings;
            (input.editorInputBehaviorInPlayMode, input.backgroundBehavior) = (_keysGoTo, _inBackground);
            Time.timeScale = 1f;
            if (_manor?.Root != null) Object.Destroy(_manor.Root);
            foreach (Object o in _owned) Object.Destroy(o);
            _owned.Clear();
        }

        private T Own<T>() where T : ScriptableObject
        {
            T made = ScriptableObject.CreateInstance<T>();
            _owned.Add(made);
            return made;
        }

        // The manor with these things in the stash, its menus open and the black before them lifted.
        private RaidSession Build(params (string id, int count)[] items)
        {
            _manor = ManorBuilder.Build(_configs, default);
            _manor.Player.SetInput(new ScriptedFighterInput());
            var stash = new StashModel();
            stash.AddGold(100);
            foreach ((string id, int count) in items) stash.Items.Add(id, count);
            _manor.Raid.UseEphemeralStash(stash);
            return _manor.Raid;
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(_keys, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(_keys, new KeyboardState());
            yield return null;
        }

        // ---------- keys ----------

        [UnityTest]
        public IEnumerator EnterOnRaid_OpensItsPage_AndOnlyTheNextEnterStartsTheRaid()
        {
            RaidSession raid = Build(("longsword", 1));
            yield return null;
            yield return null;
            Assert.AreEqual("WordRaid", EventSystem.current.currentSelectedGameObject?.name, "the first word is chosen from the start");

            yield return Press(Key.Enter);
            Assert.AreEqual(HubTab.Lobby, raid.CurrentTab, "Enter on the word opens the page");
            Assert.AreEqual(RaidSession.Phase.Stash, raid.CurrentPhase, "and no more than that");

            yield return Press(Key.Enter);
            Assert.AreEqual(RaidSession.Phase.Raid, raid.CurrentPhase, "Enter on the raid page starts it");
        }

        [UnityTest]
        public IEnumerator Enter_StartsNoRaid_FromAnotherPage_OrUnderTheSettings()
        {
            RaidSession raid = Build(("longsword", 1));
            yield return null;
            foreach (HubTab tab in new[] { HubTab.Stash, HubTab.Character, HubTab.Trader })
            {
                raid.ShowTab(tab);
                yield return null;
                yield return Press(Key.Enter);
                Assert.AreEqual(RaidSession.Phase.Stash, raid.CurrentPhase, $"Enter on {tab}");
            }

            raid.ShowTab(HubTab.Lobby);
            raid.GetComponent<PauseMenu>().Open();
            yield return null;
            EventSystem.current.SetSelectedGameObject(null);
            yield return Press(Key.Enter);
            Assert.AreEqual(RaidSession.Phase.Stash, raid.CurrentPhase, "Enter while the settings are open over the raid page");
        }

        [UnityTest]
        public IEnumerator Escape_LeadsBackToTheMainMenu_AndN_NoLongerEmptiesTheStash()
        {
            RaidSession raid = Build(("longsword", 1), ("test_trinket", 2));
            yield return null;
            raid.ShowTab(HubTab.Stash);
            yield return null;
            yield return Press(Key.N);
            Assert.AreEqual(2, raid.Stash.Items.Count("test_trinket"), "N does nothing");
            yield return Press(Key.Escape);
            Assert.AreEqual(HubTab.Home, raid.CurrentTab);
            Assert.IsFalse(raid.GetComponent<PauseMenu>().IsOpen, "and opens nothing over it");
        }

        // ---------- the figure behind them ----------

        [UnityTest]
        public IEnumerator Stage_StandsBehindTheMenus_AndIsGoneInTheRaid()
        {
            SetStage(twoKnives: false);
            RaidSession raid = Build(("longsword", 1));
            Camera players = _manor.Player.GetComponentInChildren<Camera>();
            yield return null;
            Assert.IsNotNull(raid.Stage, "this map has a place for the figure");
            Assert.IsTrue(raid.Stage.HasFigure);
            Assert.AreSame(raid.Stage.Camera, Camera.main, "one looks through the menus' own camera");
            Assert.IsFalse(players.enabled, "the player's rests");

            Assert.IsTrue(raid.BeginRaid());
            yield return null;
            Assert.IsNull(raid.Stage);
            Assert.IsTrue(players.enabled, "the player sees with their own eyes");
            Assert.AreSame(players, Camera.main);
            Assert.AreEqual(1, Camera.allCamerasCount, "nothing else is drawn meanwhile");
        }

        [UnityTest]
        public IEnumerator Figure_HoldsWhatThePlayerBrings_InTheFistThatHeldItsOwn()
        {
            SetStage(twoKnives: false);
            _fighter.HeldModel = Box("Staff", null, Vector3.zero, new Vector3(0.05f, 1.6f, 0.05f)).gameObject;
            _fighter.HeldLength = 1.6f;
            RaidSession raid = Build(("longsword", 1));
            yield return null;
            Assert.IsNotNull(raid.Stage.Held, "the player's weapon is in the figure's hand");
            Assert.AreEqual("R_wrist_023", raid.Stage.Held.transform.parent.name);
            Assert.IsFalse(Part(raid.Stage, "Sword").gameObject.activeSelf, "in place of its own");
        }

        [UnityTest]
        public IEnumerator Figure_WithAKnifeInEachHand_LaysBothDown_UnlessTheyAreWhatThePlayerBrings()
        {
            SetStage(twoKnives: true);
            _fighter.HeldModel = Box("Knife", null, Vector3.zero, new Vector3(0.05f, 0.4f, 0.05f)).gameObject;
            _fighter.Visual.Twin = true;
            RaidSession raid = Build(("longsword", 1));
            yield return null;
            Transform own = Part(raid.Stage, "Weapon"), other = Part(raid.Stage, "mixamorig:LeftHand").GetChild(0);
            Assert.IsTrue(raid.Stage.Held != null && raid.Stage.HeldBeside != null, "one of the player's pair in each hand");
            Assert.IsFalse(own.gameObject.activeSelf || other.gameObject.activeSelf, "in place of its own");

            _fighter.Visual.Twin = false;
            _fighter.WeaponItemId = "staff";
            raid.Stage.Show(_fighter);
            Assert.IsNotNull(raid.Stage.Held);
            Assert.IsNull(raid.Stage.HeldBeside, "one weapon, one hand");
            Assert.IsFalse(own.gameObject.activeSelf || other.gameObject.activeSelf, "no knife is left in either hand");

            // The rogue stood there with one of his daggers and an empty fist (2026-12-31).
            _fighter.WeaponItemId = _fighter.FigureWeapon = "daggers";
            raid.Stage.Show(_fighter);
            Assert.IsNull(raid.Stage.Held, "and when they are what the player brings");
            Assert.IsTrue(own.gameObject.activeSelf && other.gameObject.activeSelf);
        }

        // Three of the four swung their weapon about and turned their back every seven seconds (2026-12-31).
        [UnityTest]
        public IEnumerator Figure_SwaysInTheCalmPartOfHowItStands()
        {
            SetStage(twoKnives: false);
            _fighter.Figure.IdleClip = "Person_Idle";
            var stands = new AnimationClip { name = _fighter.Figure.IdleClip, legacy = true };
            stands.SetCurve("R_elbow_022", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0f, 0f, 4f, 1f));
            _owned.Add(stands);
            _fighter.Figure.Model.AddComponent<Animation>().AddClip(stands, stands.name);
            _fighter.FigureStands = new Vector2(2.5f, 3f);
            RaidSession raid = Build(("longsword", 1));
            yield return null;
            yield return null;
            Transform arm = Part(raid.Stage, "R_elbow_022");
            float least = arm.localPosition.x, most = least;
            for (float t = 0f; t < 3f; t += Mathf.Min(0.05f, Time.unscaledDeltaTime))
            {
                yield return null;
                (least, most) = (Mathf.Min(least, arm.localPosition.x), Mathf.Max(most, arm.localPosition.x));
            }
            Assert.AreEqual(2.5f / 4f, least, 0.01f, "it begins here");
            Assert.AreEqual(3f / 4f, most, 0.01f, "goes no further, and turns back");
        }

        [UnityTest]
        public IEnumerator Picture_IsPushedAside_SoThatTheFigureStandsWhereThePageWantsIt()
        {
            SetStage(twoKnives: false);
            RaidSession raid = Build(("longsword", 1));
            yield return null;
            Vector3 figure = _configs.Raid.Maps[0].FigureAt + Vector3.up;
            Vector3 stands = raid.Stage.Camera.transform.position;
            foreach (float x in new[] { 410f, 965f, 1360f })
            {
                raid.Stage.Frame(x, true, atOnce: true);
                // The page is as wide as its share of the picture: on a screen of another shape there is more beside it or above it.
                float page = Mathf.Max(MenuKit.Height, MenuKit.Width / raid.Stage.Camera.aspect), wide = page * raid.Stage.Camera.aspect;
                float at = raid.Stage.Camera.WorldToViewportPoint(figure).x * wide - (wide - MenuKit.Width) * 0.5f;
                Assert.AreEqual(x, at, 12f, "from the left of the page");
                Assert.Less((raid.Stage.Camera.transform.position - stands).magnitude, 0.05f, "the camera itself stays, so nothing comes before it");
            }
        }

        // A map entry for this scene, with a place in it, and a figure for the fighter.
        private void SetStage(bool twoKnives)
        {
            _configs.Raid.Maps = new[] { new MapEntry(SceneManager.GetActiveScene().name, "Here", "", Vector3.zero, Vector3.forward) };
            Transform body = Box("Person", null, new Vector3(0f, 0.9f, 0f), new Vector3(0.5f, 1.8f, 0.3f));
            Transform arm = Bone("R_elbow_022", body, new Vector3(0.3f, 1.2f, 0f)), hand = Bone("R_wrist_023", arm, new Vector3(0.3f, 1.1f, 0.3f));
            Box(twoKnives ? "Weapon" : "Sword", hand, new Vector3(0.3f, 1.1f, 0.6f), new Vector3(0.04f, 0.04f, 0.8f));
            if (twoKnives) Box("Weapon", Bone("mixamorig:LeftHand", body, new Vector3(-0.3f, 1.1f, 0.3f)), new Vector3(-0.3f, 1.1f, 0.6f), new Vector3(0.04f, 0.04f, 0.8f));
            var who = Own<BanditConfig>();
            (who.Model, who.ModelLength) = (body.gameObject, 1f);
            _fighter.Figure = who;
        }

        private Transform Bone(string name, Transform under, Vector3 at)
        {
            Transform bone = new GameObject(name).transform;
            bone.position = at;
            bone.SetParent(under, true);
            return bone;
        }

        private Transform Box(string name, Transform under, Vector3 at, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.name = name;
            box.transform.position = at;
            box.transform.localScale = size;
            box.transform.SetParent(under, true);
            if (under == null) _owned.Add(box);
            return box.transform;
        }

        private static Transform Part(HubStage stage, string name)
        {
            foreach (Transform part in stage.GetComponentsInChildren<Transform>(true))
                if (part.name == name) return part;
            Assert.Fail($"the figure has no {name}");
            return null;
        }

        // ---------- moving things about ----------

        [UnityTest]
        public IEnumerator RightClick_MovesAllOfAThing_AndALeftClickOne()
        {
            RaidSession raid = Build(("longsword", 1), ("test_trinket", 5));
            yield return null;
            raid.ShowTab(HubTab.Stash);
            yield return null;
            Click("StashSlot0", PointerEventData.InputButton.Left);
            Assert.AreEqual(1, Packed(raid, "test_trinket"), "one");
            Click("StashSlot0", PointerEventData.InputButton.Right);
            Assert.AreEqual(5, Packed(raid, "test_trinket"), "all the rest");
            Click("PackSlot0", PointerEventData.InputButton.Right);
            Assert.AreEqual(0, Packed(raid, "test_trinket"), "all of them back");
        }

        [UnityTest]
        public IEnumerator Treasure_LiesInFullLight_CanBeMoved_AndSaysWhyItStays()
        {
            string treasure = _configs.Shop.Treasures[0].ItemId;
            RaidSession raid = Build(("longsword", 1), (treasure, 2));
            yield return null;
            raid.ShowTab(HubTab.Stash);
            yield return null;
            var block = GameObject.Find("StashSlot0").GetComponent<Button>();
            Assert.IsTrue(block.interactable);
            Assert.AreEqual(1f, block.transform.Find("Icon").GetComponent<Image>().color.a, 0.001f, "it is not dimmed");
            Assert.IsTrue(raid.MoveInStash(treasure, 6, 9), "and has its place where the player puts it");

            Click("StashSlot0", PointerEventData.InputButton.Left);
            yield return null;
            Assert.AreEqual(0, Packed(raid, treasure));
            Assert.AreEqual("Treasure stays in the stash.", GameObject.Find("Notice").GetComponentInChildren<Text>().text);
        }

        // It lay over the heading of the page under the strip (2026-12-31).
        [UnityTest]
        public IEnumerator ShortMessage_StandsBetweenTheNamesOfThePagesAndTheGold()
        {
            RaidSession raid = Build(("longsword", 1));
            yield return null;
            raid.Stash.AddGold(12345);
            raid.ShowTab(HubTab.Character);
            yield return null;
            Assert.IsFalse(raid.ToggleSkill(SkillId.WhirlwindCleave), "it is not learnt yet");
            yield return null;
            yield return null;
            Rect said = Box("Notice");
            Text sum = GameObject.Find("HubBar/Row/Gold").GetComponent<Text>();
            Assert.Greater(said.xMin, Box("TabMerchants").xMax, "right of the last page's name");
            Assert.Less(said.xMax, Box("HubBar/Row/Gold").xMax - sum.preferredWidth * sum.canvas.scaleFactor, "left of the gold");
            Assert.GreaterOrEqual(said.yMin, Box("HubBar").yMin, "within the strip");
        }

        // A line down the room was seen where the dark behind the words ended (2026-12-31).
        [UnityTest]
        public IEnumerator Paused_TheRoomComesOutOfTheDark_WithoutAnEdge()
        {
            RaidSession raid = Build(("longsword", 1));
            yield return null;
            Assert.IsTrue(raid.BeginRaid());
            yield return null;
            raid.GetComponent<PauseMenu>().Open();
            Transform panel = GameObject.Find("PausePanel").transform;
            float dim = Kept(panel.Find("Dim").GetComponent<Image>().color.a);
            Texture2D veil = panel.Find("Veil").GetComponent<Image>().sprite.texture;
            float last = 0f;
            for (int x = 0; x < veil.width; x++)
            {
                // How bright something white looks behind both.
                float now = Mathf.LinearToGammaSpace(dim * Kept(veil.GetPixel(x, 0).a));
                Assert.AreEqual(last, now, 0.015f, "at " + x);
                last = now;
            }
            Assert.Greater(last, 0.3f, "the room can be seen on the right");
        }

        // What a layer lets through, in the steps of eight bits that a screen has.
        private static float Kept(float alpha) => 1f - Mathf.Round(alpha * 255f) / 255f;

        // The title of the main menu was seen through them (2026-12-31).
        [UnityTest]
        public IEnumerator Settings_PutThePageUnderThemOutOfSight()
        {
            RaidSession raid = Build(("longsword", 1));
            yield return null;
            var pages = GameObject.Find("HubCanvas").GetComponent<CanvasGroup>();
            Assert.AreEqual(1f, pages.alpha);
            raid.GetComponent<PauseMenu>().Open();
            Assert.AreEqual(0f, pages.alpha);
            raid.GetComponent<PauseMenu>().Close();
            Assert.AreEqual(1f, pages.alpha);
        }

        // Between two pixels they looked bold and blurred beside others (2026-12-31).
        [UnityTest]
        public IEnumerator Words_BeginOnAWholePixel()
        {
            RectTransform on = MenuKit.MakeCanvas(null, "Words", 1);
            _owned.Add(on.gameObject);
            var seen = new List<FirstCorner>();
            foreach (TextAnchor side in new[] { TextAnchor.MiddleLeft, TextAnchor.MiddleCenter, TextAnchor.MiddleRight })
                foreach (float x in new[] { 100f, 211f })
                {
                    Text words = MenuKit.Heading(on, "Words", "Iron Stance", 60, Color.white, x, 300f, 451f, side);
                    words.rectTransform.anchoredPosition += new Vector2(0.71f, 0.38f);
                    seen.Add(words.gameObject.AddComponent<FirstCorner>());
                }
            yield return null;
            yield return null;
            foreach (FirstCorner first in seen)
            {
                Vector2 at = first.transform.TransformPoint(first.At);
                Assert.AreEqual(Mathf.Round(at.x), at.x, 0.02f, "from the left");
                Assert.AreEqual(Mathf.Round(at.y), at.y, 0.02f, "from the foot");
            }
        }

        // Tells where the first letter of the words beside it is drawn.
        private sealed class FirstCorner : BaseMeshEffect
        {
            public Vector3 At;

            public override void ModifyMesh(VertexHelper mesh)
            {
                if (mesh.currentVertCount == 0) return;
                var corner = new UIVertex();
                mesh.PopulateUIVertex(ref corner, 0);
                At = corner.position;
            }
        }

        // Where it is on the screen.
        private static Rect Box(string name)
        {
            var corners = new Vector3[4];
            ((RectTransform)GameObject.Find(name).transform).GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        [UnityTest]
        public IEnumerator Sort_ForgetsWhereThingsWerePut()
        {
            RaidSession raid = Build(("longsword", 1), ("test_trinket", 2));
            yield return null;
            raid.ShowTab(HubTab.Stash);
            yield return null;
            Assert.IsTrue(raid.MoveInStash("test_trinket", 6, 9));
            raid.SortStash();
            Assert.IsTrue(raid.ItemSpot(false, "test_trinket", out int column, out int row));
            Assert.AreEqual(new Vector2Int(0, 0), new Vector2Int(column, row));
        }

        [UnityTest]
        public IEnumerator BagOnTheRaidPage_OnlyShows_WhatIsInIt()
        {
            RaidSession raid = Build(("longsword", 1), ("test_trinket", 2));
            yield return null;
            Assert.AreEqual(2, raid.PackAdd("test_trinket", 2));
            raid.ShowTab(HubTab.Lobby);
            yield return null;
            GameObject block = GameObject.Find("LobbyBagSlot0");
            Assert.IsNotNull(block, "what is packed is shown");
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, pointerDrag = block };
            ExecuteEvents.Execute(block, pointer, ExecuteEvents.beginDragHandler);
            Assert.IsNull(pointer.pointerDrag, "nothing is taken up");
            Assert.IsNull(GameObject.Find("DragGhost"));
        }

        [Test]
        public void TilesOfTreasure_GoByWhatItIsWorth()
        {
            int[] tiers = { 25, 55, 80, 120 };
            Assert.AreEqual(TileLook.Grey, MenuKit.LookOf(24, tiers));
            Assert.AreEqual(TileLook.Green, MenuKit.LookOf(25, tiers));
            Assert.AreEqual(TileLook.Blue, MenuKit.LookOf(79, tiers));
            Assert.AreEqual(TileLook.Purple, MenuKit.LookOf(80, tiers));
            Assert.AreEqual(TileLook.Orange, MenuKit.LookOf(5000, tiers));
        }

        private static int Packed(RaidSession raid, string id) => raid.CurrentLoadout().TryGetValue(id, out int count) ? count : 0;

        private static void Click(string name, PointerEventData.InputButton with)
        {
            GameObject block = GameObject.Find(name);
            Assert.IsNotNull(block, name);
            ExecuteEvents.Execute(block, new PointerEventData(EventSystem.current) { button = with }, ExecuteEvents.pointerClickHandler);
        }

        // ---------- what is asked for twice ----------

        [UnityTest]
        public IEnumerator StartAgain_EmptiesTheStash_OnlyWhenAskedTwice()
        {
            RaidSession raid = Build(("longsword", 1), ("test_trinket", 2));
            yield return null;
            var settings = raid.GetComponent<PauseMenu>();
            settings.Open();
            Click("GiveUp", PointerEventData.InputButton.Left);
            Assert.AreEqual(2, raid.Stash.Items.Count("test_trinket"), "asked once");
            Assert.IsTrue(settings.IsOpen);
            Click("GiveUp", PointerEventData.InputButton.Left);
            Assert.AreEqual(0, raid.Stash.Items.Count("test_trinket"), "asked twice");
            Assert.IsFalse(settings.IsOpen);
        }

        [UnityTest]
        public IEnumerator GiveUpTheRaid_IsMeant_OnlyWhenAskedTwice_AndForgottenOnceTheMenuIsClosed()
        {
            RaidSession raid = Build(("longsword", 1));
            yield return null;
            Assert.IsTrue(raid.BeginRaid());
            yield return null;
            var pause = raid.GetComponent<PauseMenu>();
            pause.Open();
            Click("GiveUp", PointerEventData.InputButton.Left);
            pause.Close();
            pause.Open();
            Click("GiveUp", PointerEventData.InputButton.Left);
            Assert.AreEqual(RaidSession.Phase.Raid, raid.CurrentPhase, "asked once, let be, and asked once again");
            Click("GiveUp", PointerEventData.InputButton.Left);
            Assert.AreEqual(RaidSession.Phase.Summary, raid.CurrentPhase);
        }
    }
}
