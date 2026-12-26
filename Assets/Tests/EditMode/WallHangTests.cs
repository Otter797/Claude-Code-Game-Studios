using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Game;
using Gravelight.Loot;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>How pictures, mirrors and wall loot are sat on the wall behind them, clear of its timbers.</summary>
    public class WallHangTests
    {
        private const float Tolerance = 0.0005f;
        private const float Margin = 0.03f;
        private const float Reach = 1.2f;

        // A wall whose face is the plane z = 5, seen from the room on its -Z side, with two studs standing 0.1 m proud of it.
        private static readonly Bounds Wall = new Bounds(new Vector3(0f, 2f, 5.25f), new Vector3(10f, 4f, 0.5f));
        private const float Face = 5f;
        private const float StudFace = 4.9f;
        private static readonly Bounds[] Studs =
        {
            new Bounds(new Vector3(-0.8f, 2f, 4.95f), new Vector3(0.24f, 4f, 0.1f)),
            new Bounds(new Vector3(0.8f, 2f, 4.95f), new Vector3(0.24f, 4f, 0.1f)),
        };

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made)
                if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        // A flat piece facing the room (-Z), its middle at the given place.
        private Transform Picture(float x, float y, float z, float width, float height = 0.8f, float depth = 0.04f)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(go);
            go.transform.localScale = new Vector3(width, height, depth);
            go.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0f, 180f, 0f));
            return go.transform;
        }

        private static Bounds BoundsOf(Transform piece)
        {
            Assert.IsTrue(WallHang.TryBounds(piece, out Bounds b), "the piece draws something");
            return b;
        }

        [Test]
        public void Between_APieceClearOfEveryTimber_StaysWhereItIs()
        {
            var timbers = new[] { new Vector2(0f, 0.24f), new Vector2(1.6f, 1.84f) };
            Assert.IsTrue(WallHang.Between(0.92f, 0.6f, timbers, Margin, Reach, out float settled));
            Assert.AreEqual(0.92f, settled, Tolerance);
        }

        [Test]
        public void Between_ATimberBehindThePiece_MovesItToTheNearestGapItFits()
        {
            var timbers = new[] { new Vector2(0f, 0.24f), new Vector2(1.6f, 1.84f), new Vector2(3.2f, 3.44f) };
            // 1 m wide with 3 cm either side: in the first gap its middle can reach 1.07, in the second it starts at 2.37.
            Assert.IsTrue(WallHang.Between(1.5f, 1f, timbers, Margin, Reach, out float settled));
            Assert.AreEqual(1.07f, settled, Tolerance, "the nearer gap wins");
        }

        [Test]
        public void Between_NoGapWideEnough_SaysSoAndMovesNothing()
        {
            var timbers = new[] { new Vector2(0f, 0.24f), new Vector2(1.6f, 1.84f), new Vector2(3.2f, 3.44f) };
            Assert.IsFalse(WallHang.Between(1.5f, 1.5f, timbers, Margin, Reach, out float settled));
            Assert.AreEqual(1.5f, settled, Tolerance);
        }

        [Test]
        public void Between_AGapFurtherThanTheReach_IsNotUsed()
        {
            var timbers = new[] { new Vector2(0f, 0.24f), new Vector2(1.6f, 1.84f), new Vector2(3.2f, 3.44f) };
            Assert.IsFalse(WallHang.Between(1.72f, 1f, timbers, Margin, 0.3f, out float settled));
            Assert.AreEqual(1.72f, settled, Tolerance);
        }

        [Test]
        public void Between_PastTheLastTimber_IsNotAGap()
        {
            // Beyond the end timber is a corner or a doorway, not plaster to hang on.
            var timbers = new[] { new Vector2(1f, 1.24f) };
            Assert.IsFalse(WallHang.Between(1.1f, 0.5f, timbers, Margin, Reach, out _));
        }

        [Test]
        public void Between_TimbersThatOverlap_CountAsOne()
        {
            var timbers = new[] { new Vector2(0.25f, 0.6f), new Vector2(0f, 0.3f), new Vector2(2f, 2.2f) };
            Assert.IsTrue(WallHang.Between(0.5f, 0.4f, timbers, Margin, Reach, out float settled));
            Assert.AreEqual(0.83f, settled, Tolerance, "it clears the far edge of the doubled timber");
        }

        [Test]
        public void Settle_APieceSetInsideTheWall_ComesOutOntoThePlaster()
        {
            // Laid out for a bare wall line: its back is 7 cm inside the wall (the manor's portraits were).
            Transform picture = Picture(0f, 1.6f, 5.05f, 1f);
            Assert.IsTrue(WallHang.Settle(picture, new[] { Wall }, Studs));
            Bounds b = BoundsOf(picture);
            Assert.AreEqual(Face - WallHang.Gap, b.max.z, Tolerance, "its back rests on the plaster");
            Assert.AreEqual(0f, b.center.x, Tolerance, "it fitted between the studs where it was");
        }

        [Test]
        public void Settle_APieceHangingOffTheWall_IsPushedBackOntoIt()
        {
            Transform picture = Picture(0f, 1.6f, 4.7f, 1f);
            Assert.IsTrue(WallHang.Settle(picture, new[] { Wall }, Studs));
            Assert.AreEqual(Face - WallHang.Gap, BoundsOf(picture).max.z, Tolerance);
        }

        [Test]
        public void Settle_AStudBehindThePiece_SlidesItToThePlasterBesideTheStud()
        {
            Transform picture = Picture(0.7f, 1.6f, 5.05f, 1f);
            Assert.IsTrue(WallHang.Settle(picture, new[] { Wall }, Studs));
            Bounds b = BoundsOf(picture);
            Assert.AreEqual(0.15f, b.center.x, Tolerance, "as far as the stud's edge, with the margin kept");
            Assert.AreEqual(Face - WallHang.Gap, b.max.z, Tolerance);
        }

        [Test]
        public void Settle_APieceTooWideForTheGap_HangsOnTheTimbers()
        {
            Transform picture = Picture(0f, 1.6f, 5.05f, 1.5f);
            Assert.IsTrue(WallHang.Settle(picture, new[] { Wall }, Studs));
            Bounds b = BoundsOf(picture);
            Assert.AreEqual(StudFace - WallHang.Gap, b.max.z, Tolerance, "its back rests on the studs' faces, not in them");
            Assert.AreEqual(0f, b.center.x, Tolerance);
        }

        [Test]
        public void Settle_ARailBelowThePiece_DoesNotHoldItOffThePlaster()
        {
            // The picture's bottom edge is at 1.2 m; the rail's top is at 1.14 m.
            var timbers = new List<Bounds>(Studs) { new Bounds(new Vector3(0f, 1.05f, 4.95f), new Vector3(10f, 0.176f, 0.1f)) };
            Transform picture = Picture(0f, 1.6f, 5.05f, 1f);
            Assert.IsTrue(WallHang.Settle(picture, new[] { Wall }, timbers));
            Assert.AreEqual(Face - WallHang.Gap, BoundsOf(picture).max.z, Tolerance);
        }

        [Test]
        public void Settle_WithNoWallBehind_LeavesThePieceAlone()
        {
            Transform picture = Picture(0f, 1.6f, 2f, 1f);
            Vector3 before = picture.position;
            Assert.IsFalse(WallHang.Settle(picture, new[] { Wall }, Studs));
            Assert.AreEqual(before, picture.position);
        }

        // A little manor: one wall with its two studs, and things hung or stood against it.
        private Transform Manor(out Transform frame, out Transform mirror, out Transform shelf, out Transform portrait, out Transform seal)
        {
            var root = new GameObject("Root");
            _made.Add(root);
            Transform Child(Transform parent, string name)
            {
                var child = new GameObject(name).transform;
                child.SetParent(parent, false);
                return child;
            }
            void Solid(Transform parent, string name, Bounds b)
            {
                Transform cube = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                cube.name = name;
                cube.SetParent(parent, false);
                cube.position = b.center;
                cube.localScale = b.size;
            }
            Transform Hung(Transform parent, string name, float x)
            {
                Transform piece = Picture(x, 1.6f, 5.05f, 0.5f);
                piece.name = name;
                piece.SetParent(parent, true);
                return piece;
            }
            Transform structure = Child(root.transform, "Structure");
            Solid(structure, "Wall0", Wall);
            Transform timber = Child(structure, "TimberFrame");
            Solid(timber, "Stud_0", Studs[0]);
            Solid(timber, "Stud_1", Studs[1]);
            Transform decor = Child(root.transform, "Decor");
            frame = Hung(decor, "frame_tall", -2f);
            mirror = Hung(decor, "mirror", 0f);
            shelf = Hung(decor, "shelf", 2f);
            Transform loot = Child(root.transform, "Loot");
            portrait = Hung(loot, "Portrait", -3.5f);
            portrait.gameObject.AddComponent<LootInteractable>().Configure(LootKind.HiddenMechanism, "Portrait", false, null, null);
            seal = Hung(loot, "Seal", 3.5f);
            seal.gameObject.AddComponent<LootInteractable>().Configure(LootKind.AlchemistSeal, "Seal", false, null, null);
            return root.transform;
        }

        [Test]
        public void HangOnWalls_SettlesPicturesMirrorsAndPortraits_AndNothingElse()
        {
            Transform root = Manor(out Transform frame, out Transform mirror, out Transform shelf, out Transform portrait, out Transform seal);
            var layout = ScriptableObject.CreateInstance<ManorConfig>();
            _made.Add(layout);

            ManorBuilder.HangOnWalls(root, layout, null);

            foreach (Transform piece in new[] { frame, mirror, portrait })
                Assert.AreEqual(Face - WallHang.Gap, BoundsOf(piece).max.z, Tolerance, piece.name + " came out of the wall onto the plaster");
            foreach (Transform piece in new[] { shelf, seal })
                Assert.AreEqual(5.07f, BoundsOf(piece).max.z, Tolerance, piece.name + " is not something this hangs");
        }

        [Test]
        public void HangOnWalls_LeavesWallsDressedInKitBricksAlone()
        {
            Transform root = Manor(out Transform frame, out _, out _, out Transform portrait, out _);
            var layout = ScriptableObject.CreateInstance<ManorConfig>();
            _made.Add(layout);
            layout.TimberFramed = false;
            var kit = ScriptableObject.CreateInstance<PropModels>();
            _made.Add(kit);
            var brick = new GameObject("KitWall");
            _made.Add(brick);
            kit.KitWall = brick;

            ManorBuilder.HangOnWalls(root, layout, kit);

            Assert.AreEqual(5.07f, BoundsOf(frame).max.z, Tolerance, "placed by the brick cladding's own offsets");
            Assert.AreEqual(5.07f, BoundsOf(portrait).max.z, Tolerance);
        }

        [Test]
        public void Hangs_IsForFlatThingsOffTheFloor()
        {
            Assert.IsTrue(WallHang.Hangs(Picture(0f, 1.6f, 4.9f, 1f)), "a picture");
            Assert.IsFalse(WallHang.Hangs(Picture(3f, 1.6f, 4.8f, 1f, 0.8f, 0.4f)), "a cupboard is too deep");
            Assert.IsFalse(WallHang.Hangs(Picture(6f, 0.5f, 4.9f, 1f)), "a board standing on the floor");
        }
    }
}
