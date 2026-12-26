using Gravelight.Config;
using Gravelight.Game;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The manor's ceilings: arch shape, per-room styles, and that every roof seals its room.</summary>
    public sealed class ManorCeilingTests
    {
        private const float Spring = 4.6f;
        private const float Inset = 2.17f;

        private ManorConfig _layout;
        private Transform _parent;

        [SetUp]
        public void SetUp()
        {
            _layout = ScriptableObject.CreateInstance<ManorConfig>();
            _parent = new GameObject("Ceilings").transform;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_parent.gameObject);
            Object.DestroyImmediate(_layout);
        }

        [Test]
        public void ArchShape_IsOneAtTheCrown_ZeroAtTheSpringing_SymmetricAndFalling()
        {
            foreach (float fullness in new[] { 0.2f, 0.6f, 1f })
            {
                Assert.AreEqual(1f, ManorCeilings.ArchShape(0f, fullness), 1e-4f);
                Assert.AreEqual(0f, ManorCeilings.ArchShape(1f, fullness), 1e-4f);
                Assert.AreEqual(0f, ManorCeilings.ArchShape(-1f, fullness), 1e-4f);
                float previous = 1f;
                for (float a = 0.1f; a <= 1f; a += 0.1f)
                {
                    float h = ManorCeilings.ArchShape(a, fullness);
                    Assert.AreEqual(h, ManorCeilings.ArchShape(-a, fullness), 1e-5f, "symmetric");
                    Assert.LessOrEqual(h, previous + 1e-5f, "falls from the crown");
                    previous = h;
                }
            }
        }

        [Test]
        public void CeilingFor_GivesTheRoomItsOwnStyle_OrTheDefault()
        {
            Assert.AreEqual(CeilingStyle.Groin, _layout.CeilingFor("Chapel").Style);
            Assert.AreEqual(CeilingStyle.Barrel, _layout.CeilingFor("Crypt").Style);
            Assert.AreEqual(CeilingStyle.Beams, _layout.CeilingFor("Great Hall").Style);
            RoomCeiling unknown = _layout.CeilingFor("Broom Cupboard");
            Assert.AreEqual(_layout.DefaultCeiling.Style, unknown.Style);
            Assert.AreEqual("Broom Cupboard", unknown.Room);
        }

        [Test]
        public void EveryStyle_IsSealedByItsRoof_AndStartsAtTheSpringing()
        {
            var room = new ManorRoom("Test", new Vector2(10f, -4f), new Vector2(16f, 12f));
            foreach (CeilingStyle style in System.Enum.GetValues(typeof(CeilingStyle)))
            {
                Transform root = ManorCeilings.BuildRoom(_parent, _layout, room, new RoomCeiling("Test", style, 2f, 1.6f), default, Inset, Spring);
                Transform slab = root.Find("Slab");
                Assert.IsNotNull(slab, style + ": a roof slab");
                float slabBottom = slab.GetComponent<Renderer>().bounds.min.y;
                float lowest = float.MaxValue;
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
                {
                    if (r.transform == slab || r.name.StartsWith("Parapet")) continue;
                    Assert.LessOrEqual(r.bounds.max.y, slabBottom + 1e-3f, $"{style}: {r.name} pokes through the roof");
                    lowest = Mathf.Min(lowest, r.bounds.min.y);
                }
                Assert.Greater(lowest, Spring - 0.7f, style + ": nothing hangs low enough to hit");
                Assert.GreaterOrEqual(slabBottom, _layout.WallHeight, style + ": the roof is no lower than the walls");
                Object.DestroyImmediate(root.gameObject);
            }
        }

        [Test]
        public void Vaults_RiseToTheirCrown_AndMeetTheWallsAtTheSpringing()
        {
            var room = new ManorRoom("Test", Vector2.zero, new Vector2(16f, 16f));
            Vector2 half = ManorCeilings.InnerHalf(room, Inset);
            foreach (CeilingStyle style in new[] { CeilingStyle.Barrel, CeilingStyle.Groin })
            {
                Transform root = ManorCeilings.BuildRoom(_parent, _layout, room, new RoomCeiling("Test", style, 2f, 1.6f), default, Inset, Spring);
                Mesh vault = root.Find("Vault").GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual(Spring + 2f, vault.bounds.max.y, 0.02f, style + ": crown");
                Assert.AreEqual(Spring, vault.bounds.min.y, 0.02f, style + ": springing");
                Assert.AreEqual(half.x, vault.bounds.extents.x, 0.02f, style + ": spans the room inside its walls");
                Vector3 centre = vault.bounds.center;
                foreach (Vector3 n in vault.normals)
                    Assert.Less(n.y, 0.05f, style + ": faces down into the room");
                Assert.AreEqual(0f, centre.x, 0.02f);
                Object.DestroyImmediate(root.gameObject);
            }
        }

        [Test]
        public void Ceilings_WearTheirOwnBoardTimberAndStone()
        {
            var room = new ManorRoom("Test", Vector2.zero, new Vector2(16f, 12f));
            var m = new ArenaMaterials
            {
                Roof = new Material(Shader.Find("Hidden/InternalErrorShader")) { name = "Roof" },
                Pillar = new Material(Shader.Find("Hidden/InternalErrorShader")) { name = "Pillar" },
                CeilingBoards = new Material(Shader.Find("Hidden/InternalErrorShader")) { name = "Boards" },
                CeilingTimber = new Material(Shader.Find("Hidden/InternalErrorShader")) { name = "Timber" },
                CeilingStone = new Material(Shader.Find("Hidden/InternalErrorShader")) { name = "Stone" },
            };
            Material Of(Transform root, string child) => root.Find(child).GetComponent<Renderer>().sharedMaterial;

            Transform beams = ManorCeilings.BuildRoom(_parent, _layout, room, new RoomCeiling("Test", CeilingStyle.Joists, 0f, 0.7f), m, Inset, Spring);
            Assert.AreSame(m.CeilingBoards, Of(beams, "Boards"));
            Assert.AreSame(m.CeilingTimber, Of(beams, "SummerBeam"));
            Assert.AreSame(m.Roof, Of(beams, "Slab"), "the roof above stays plain");

            Transform vault = ManorCeilings.BuildRoom(_parent, _layout, room, new RoomCeiling("Test", CeilingStyle.Groin, 2f, 0f), m, Inset, Spring);
            Assert.AreSame(m.CeilingStone, Of(vault, "Vault"));
            Assert.AreSame(m.Pillar, Of(vault, "Ribs"), "ribs keep the walls' dressed stone");

            foreach (Material mat in new[] { m.Roof, m.Pillar, m.CeilingBoards, m.CeilingTimber, m.CeilingStone })
                Object.DestroyImmediate(mat);
        }

        [Test]
        public void Build_LeavesOpenRoomsToTheSky()
        {
            ManorCeilings.Build(_parent, _layout, new[] { "Gatehouse" }, default, Inset, Spring);
            Assert.IsNull(_parent.Find("Roof_Gatehouse"));
            Assert.IsNotNull(_parent.Find("Roof_Chapel"));
            Assert.AreEqual(_layout.Rooms.Length - 1, _parent.childCount);
        }
    }
}
