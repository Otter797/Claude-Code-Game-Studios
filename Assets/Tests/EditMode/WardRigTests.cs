using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Loot;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The ward on a vault's doors: its figure, how that lies on the wood of the game's own doors, and the relic it is touched with.</summary>
    public class WardRigTests
    {
        // How finely the figure is looked at, and how far from a hole in the doors a ring has to stay, metres.
        private const float Step = 0.003f, OffHoles = 0.016f;

        private GameObject _root;
        private LootConfig _loot;

        [SetUp]
        public void SetUp()
        {
            _loot = AssetDatabase.LoadAssetAtPath<LootConfig>("Assets/Gravelight/Config/LootConfig.asset");
            Assume.That(_loot != null && _loot.WardMark != null && _loot.VaultDoorModel != null, "the game has doors, and a ward for them");
            _root = new GameObject("Vault");
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        private LootInteractable Build(LootConfig loot) =>
            LootBuilder.Build(_root.transform, new[] { new LootSpot(LootKind.RuneVault, "Warded vault", new Vector3(3f, 0f, -2f), 90f) }, loot, null, Vector3.zero, 4f, true).Loot.Single();

        // A mark on the doors: the part of the figure that it shows, the leaf it hangs on, and its pieces, told from the ward's middle as who
        // stands before it sees them: to the right, up, and out.
        private sealed class Mark
        {
            internal int Part;
            internal Transform Leaf;
            internal Mesh Mesh;
            internal Vector3[] Points;
            internal readonly List<Rect> Pieces = new List<Rect>();
            internal readonly List<Vector3> Middles = new List<Vector3>();
        }

        private List<Mark> Marks(Transform visual)
        {
            var marks = new List<Mark>();
            foreach (MeshFilter shape in visual.GetComponentsInChildren<MeshFilter>().Where(m => m.name.StartsWith(WardRig.MarkName)))
            {
                var mark = new Mark { Part = int.Parse(shape.name.Substring(WardRig.MarkName.Length + 1)), Leaf = shape.transform.parent, Mesh = shape.sharedMesh };
                mark.Points = mark.Mesh.vertices.Select(p => Seen(visual, shape.transform.TransformPoint(p))).ToArray();
                int[] corners = mark.Mesh.triangles;
                for (int i = 0; i < corners.Length; i += 6)
                {
                    Vector3[] four = corners.Skip(i).Take(6).Select(c => mark.Points[c]).ToArray();
                    mark.Pieces.Add(Rect.MinMaxRect(four.Min(p => p.x), four.Min(p => p.y), four.Max(p => p.x), four.Max(p => p.y)));
                    mark.Middles.Add(new Vector3(four.Average(p => p.x), four.Average(p => p.y), four.Average(p => p.z)));
                }
                marks.Add(mark);
            }
            return marks;
        }

        private Vector3 Seen(Transform visual, Vector3 world)
        {
            Vector3 at = visual.InverseTransformPoint(world);
            return new Vector3(-at.x, at.y - _loot.WardHeight, at.z);
        }

        // The doors as they are without a ward on them, and which leaf each of the shapes is of.
        private TouchField Doors(Transform visual, out Transform[] leafOf)
        {
            var shapes = new List<MeshFilter>();
            var of = new List<Transform>();
            foreach (Transform leaf in LootInteractable.Leaves(visual))
                foreach (MeshFilter shape in leaf.GetComponentsInChildren<MeshFilter>())
                {
                    shapes.Add(shape);
                    of.Add(leaf);
                }
            leafOf = of.ToArray();
            return TouchField.Measure(new Pose(visual.TransformPoint(Vector3.up * _loot.WardHeight), visual.rotation), shapes, new Rect(-0.55f, -0.55f, 1.1f, 1.1f));
        }

        [Test]
        public void TheFigure_HasSixRunes_RoundItClockwiseFromTheTop()
        {
            Assert.AreEqual(6, WardFigure.Runes);
            for (int rune = 0; rune < WardFigure.Runes; rune++)
            {
                Vector2 at = WardFigure.RuneAt(rune);
                Assert.AreEqual(60f * rune, Mathf.Repeat(Mathf.Atan2(at.x, at.y) * Mathf.Rad2Deg, 360f), 0.01f, $"rune {rune}, degrees");
                int part = WardFigure.FirstRune + rune, places = 0;
                for (float x = -0.06f; x <= 0.06f; x += Step)
                    for (float y = -0.06f; y <= 0.06f; y += Step)
                    {
                        Vector2 place = at + new Vector2(x, y);
                        if (WardFigure.Away(place, part) >= 0f) continue;
                        places++;
                        Assert.AreEqual(part, WardFigure.Nearest(place, out _), $"{place:F3} is of rune {rune}");
                    }
                Assert.Greater(places, 40, $"rune {rune} is there");
                Assert.Less(WardFigure.Away(WardFigure.FootOf(rune), part), 0.025f, $"it is touched at its foot, or between its feet, rune {rune}");
                Assert.Less(WardFigure.FootOf(rune).y, at.y - 0.02f);
            }
            for (int ring = 0; ring < WardFigure.Rings; ring++)
                for (float share = 0f; share < 1f; share += 0.083f)
                    Assert.Less(WardFigure.Away(WardFigure.RimAt(ring, share), ring), 0.012f, $"a place on ring {ring}, {share:0.00} round it");
        }

        [Test]
        public void EveryRune_IsWholeOnTheDoors()
        {
            Transform visual = Build(_loot).transform.Find("Visual");
            Assert.IsNotNull(WardRig.Fit(visual, _loot, null));
            List<Mark> marks = Marks(visual);
            for (int rune = 0; rune < WardFigure.Runes; rune++)
            {
                int part = WardFigure.FirstRune + rune;
                Rect[] pieces = marks.Where(m => m.Part == part).SelectMany(m => m.Pieces).ToArray();
                for (float x = -0.06f; x <= 0.06f; x += Step)
                    for (float y = -0.06f; y <= 0.06f; y += Step)
                    {
                        Vector2 place = WardFigure.RuneAt(rune) + new Vector2(x, y);
                        if (WardFigure.Away(place, part) < 0f) Assert.IsTrue(pieces.Any(p => p.Contains(place)), $"rune {rune} is on the wood at {place:F3}");
                    }
            }
            foreach (int ring in new[] { WardFigure.InnerRing, WardFigure.Wheel })
                for (float share = 0f; share < 1f; share += 0.031f)
                    Assert.IsTrue(marks.Any(m => m.Part == ring && m.Pieces.Any(p => p.Contains(WardFigure.RimAt(ring, share)))) || ring == WardFigure.Wheel && WardFigure.Away(WardFigure.RimAt(ring, share), ring) > 0f, $"ring {ring} is closed, {share:0.00} round it");
        }

        [Test]
        public void ItLiesOnTheWood_NotInIt_AndNotOverTheWindows()
        {
            Transform visual = Build(_loot).transform.Find("Visual");
            TouchField doors = Doors(visual, out Transform[] leafOf);
            WardRig.Fit(visual, _loot, null);
            var over = new List<float>();
            foreach (Mark mark in Marks(visual))
                foreach (Vector3 middle in mark.Middles)
                {
                    var at = new Vector2(-middle.x, middle.y);
                    int whose = doors.Whose(at);
                    Assert.GreaterOrEqual(whose, 0, $"there is wood under part {mark.Part} at {(Vector2)middle:F3}");
                    Assert.AreSame(leafOf[whose], mark.Leaf, $"it hangs on the leaf that it is burnt into, part {mark.Part} at {(Vector2)middle:F3}");
                    if (mark.Part < WardFigure.FirstRune)
                    {
                        for (float a = 0f; a < 6.2f; a += 0.785f)
                            Assert.GreaterOrEqual(doors.Whose(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * OffHoles), 0, $"ring {mark.Part} ends before a window's frame, {(Vector2)middle:F3}");
                        continue;   // it passes behind the rings of the handles
                    }
                    over.Add(middle.z - doors.Out(at));
                }
            over.Sort();
            Assert.Greater(over[over.Count / 25], 0.0005f, "the runes are not in it, but where one goes behind a nail, metres");
            Assert.Less(over[over.Count / 2], 0.004f, "they lie on it, metres");
        }

        [Test]
        public void WhoStandsBeforeIt_SeesItTheRightWayRound()
        {
            Transform visual = Build(_loot).transform.Find("Visual");
            WardRig rig = WardRig.Fit(visual, _loot, null);
            Vector3 right = Vector3.Cross(Vector3.up, -visual.forward);   // of who looks at the doors
            Assert.AreEqual(0.2f, Vector3.Dot(rig.World(new Vector3(0.2f, 0f, 0f)) - rig.World(Vector3.zero), right), 1e-4f);
            foreach (Mark mark in Marks(visual))
            {
                Vector2[] picture = mark.Mesh.uv;
                for (int i = 0; i < picture.Length; i++) Assert.Less(Vector2.Distance(picture[i], (Vector2)mark.Points[i] + Vector2.one * 0.5f), 1e-4f, $"part {mark.Part} shows that place of the picture which is there");
                Transform shape = visual.GetComponentsInChildren<MeshFilter>().First(m => m.sharedMesh == mark.Mesh).transform;
                Vector3[] points = mark.Mesh.vertices;
                int[] corners = mark.Mesh.triangles;
                for (int i = 0; i < corners.Length; i += 3)
                {
                    Vector3 a = shape.TransformPoint(points[corners[i]]), b = shape.TransformPoint(points[corners[i + 1]]), c = shape.TransformPoint(points[corners[i + 2]]);
                    Assert.Greater(Vector3.Dot(Vector3.Cross(b - a, c - a), visual.forward), 0f, "its front is towards them");
                }
            }
        }

        [Test]
        public void OnceOpen_ItsDoorsStandAsThoseOfOneThatWasNeverWarded()
        {
            LootInteractable warded = Build(_loot), other = Build(_loot);
            Transform[] mine = LootInteractable.Leaves(warded.transform.Find("Visual")).ToArray(), its = LootInteractable.Leaves(other.transform.Find("Visual")).ToArray();
            WardRig rig = WardRig.Fit(warded.transform.Find("Visual"), _loot, null);
            for (int i = 0; i < mine.Length; i++) Assert.Less(Quaternion.Angle(mine[i].localRotation, its[i].localRotation), 0.01f, "they are not moved by laying it on them");
            rig.Settle();
            Assert.IsTrue(rig.Open);
            other.ShowOpened();
            for (int i = 0; i < mine.Length; i++) Assert.Less(Quaternion.Angle(mine[i].localRotation, its[i].localRotation), 0.01f, "open");
            Assert.IsTrue(Enumerable.Range(0, WardFigure.Parts).All(rig.IsOut), "and it has burnt out");
        }

        [Test]
        public void WithoutAPictureOfIt_ThereIsAGlowingDiscAsBefore()
        {
            LootConfig bare = Object.Instantiate(_loot);
            bare.WardMark = null;
            try
            {
                Transform visual = Build(bare).transform.Find("Visual");
                Assert.IsNull(WardRig.Fit(visual, bare, null));
                Assert.IsNotNull(visual.Find("Sigil"));
                Assert.IsNull(Build(_loot).transform.Find("Visual").Find("Sigil"), "the ward takes its place");
            }
            finally
            {
                Object.DestroyImmediate(bare);
            }
        }

        [Test]
        public void TheRelic_IsHeldByItsCord_ItsPointAhead_AndNothingOfItFloats()
        {
            Assert.IsNotNull(_loot.HeldRelicModel);
            Bounds Of(string part) => _loot.HeldRelicModel.transform.Find(part).GetComponent<MeshFilter>().sharedMesh.bounds;
            Vector3 At(string part, Vector3 p) => _loot.HeldRelicModel.transform.Find(part).localToWorldMatrix.MultiplyPoint3x4(p);
            Bounds cord = Of("Cord"), heart = Of("Heart");
            Vector3[] gold = _loot.HeldRelicModel.transform.Find("Gold").GetComponent<MeshFilter>().sharedMesh.vertices.Select(p => At("Gold", p)).ToArray();
            Assert.Less(cord.min.y, -0.03f, "the fist, which is at 0, is round the cord, metres");
            Assert.Greater(cord.max.y, 0.03f);
            Assert.That(gold.Max(p => p.y), Is.InRange(0.12f, 0.15f), "its point is ahead of the fist, metres");
            Assert.Less(gold.Min(p => p.y), cord.max.y, "its loop is on the cord");
            Assert.Greater(gold.Max(p => p.x) - gold.Min(p => p.x), 3f * (gold.Max(p => p.z) - gold.Min(p => p.z)), "its broad side is to +Z");
            // Its three plates do not touch one another: the glass that is set between them has to reach into each.
            var all = new Bounds(gold[0], Vector3.zero);
            foreach (Vector3 p in gold) all.Encapsulate(p);
            foreach (Vector3 plate in new[] { new Vector3(-0.5f, 0.35f), new Vector3(0.5f, 0.35f), new Vector3(0f, -0.4f) })
            {
                Vector3 middle = all.center + Vector3.Scale(plate, all.extents);
                Assert.Less(gold.Min(p => Vector2.Distance(p, middle)), 0.03f, $"there is a plate about {middle:F3}");
                Assert.IsTrue(heart.Contains(middle), $"and the glass goes on to its middle, {middle:F3}");
            }
            Assert.IsTrue(_loot.HeldRelicModel.transform.Find("Heart").GetComponent<Renderer>().sharedMaterial.HasProperty("_EmissiveColor"), "it can light up");
        }
    }
}
