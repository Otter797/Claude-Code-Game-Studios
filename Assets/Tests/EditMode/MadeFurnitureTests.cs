using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.EditorTools;
using Gravelight.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The furniture that is made in code: oak tables and benches, candles, cloths, shields and firewood, and what stands under the city. (More about the latter in UndercityPiecesTests.)</summary>
    public sealed class MadeFurnitureTests
    {
        // The most triangles one of them may have. The trophy's two swords are scans; a stack of bones has six hundred of them, and lighter copies for further off.
        private static int Most(string id) => id == HouseShield.Trophy ? 20000 : id == BoneWall.Wall ? 140000 : id == CaskRack.Id ? 22000 : id == CellCage.Id ? 16000 : id == Box ? 12000 : id == BoneWall.Loose ? 6000 : 4500;
        // The strongbox is loot, not furniture: it is not in the catalogue.
        private const string Box = "strongbox";
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void Clear()
        {
            _made.ForEach(Object.DestroyImmediate);
            _made.Clear();
        }

        private static IEnumerable<string> Pieces() => OakFurniture.Ids.Concat(Candles.Ids).Concat(WallCloth.Ids).Concat(HouseShield.Ids).Append(Firewood.Id)
            .Concat(BoneWall.Ids).Concat(WaterWorks.Ids).Append(CellCage.Id).Append(CaskRack.Id);

        private static IEnumerable<string> PiecesAndBox() => Pieces().Append(Box);

        private static GameObject Prefab(string id) =>
            OakFurniture.Ids.Contains(id) ? OakFurniture.Build(id) : Candles.Ids.Contains(id) ? Candles.Build(id) : WallCloth.Ids.Contains(id) ? WallCloth.Build(id)
            : HouseShield.Ids.Contains(id) ? HouseShield.Build(id) : BoneWall.Ids.Contains(id) ? BoneWall.Build(id) : WaterWorks.Ids.Contains(id) ? WaterWorks.Build(id)
            : id == CellCage.Id ? CellCage.Build() : id == CaskRack.Id ? CaskRack.Build() : id == Box ? Strongbox.Build() : Firewood.Build();

        // The piece at the origin, as a map stands it.
        private Transform Stand(string id)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<DecorCatalog>("Assets/Gravelight/Config/DecorCatalog.asset");
            Assert.IsTrue(catalog.TryFind(id, out DecorEntry entry), id + " is not in the catalogue");
            Assert.AreEqual(AssetDatabase.GetAssetPath(Prefab(id)), AssetDatabase.GetAssetPath(entry.Model), id + ": the model in the catalogue");
            var root = new GameObject("Root");
            _made.Add(root);
            return DecorBuilder.Build(root.transform, new[] { new DecorSpot(id, 0f, 0f, 0f) }, catalog).GetChild(0);
        }

        private static IEnumerable<MeshFilter> Parts(GameObject of) => of.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name != "Flames");   // those are cards, seen from both sides

        [TestCaseSource(nameof(Pieces))]
        public void APiece_StandsInTheMaps_AsItWasDrawn(string id)
        {
            Transform piece = Stand(id);
            Assert.AreEqual(1f, piece.Find("Model").localScale.y, 0.002f, "neither shrunk nor stretched");
            Assert.AreEqual(0f, ModelFit.LocalBounds(piece, piece.gameObject).min.y, 0.001f, "its lowest point");
            int triangles = piece.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3);
            Assert.Less(triangles, Most(id), "triangles");
        }

        [Test]
        public void TheStrongbox_IsLight_AndStandsOnItsFeet()
        {
            MeshFilter[] parts = Prefab(Box).GetComponentsInChildren<MeshFilter>();
            Assert.Less(parts.Sum(p => p.sharedMesh.triangles.Length / 3), Most(Box), "triangles");
            Assert.AreEqual(0f, parts.Min(p => p.transform.TransformPoint(p.sharedMesh.bounds.min).y), 0.001f, "its lowest point");
        }

        [TestCaseSource(nameof(PiecesAndBox))]
        public void EveryFaceOfAPiece_LooksTheWayItsCornersDo(string id)
        {
            foreach (MeshFilter part in Parts(Prefab(id)))
            {
                if (part.name.StartsWith("Sword")) continue;   // not made here
                Mesh mesh = part.sharedMesh;
                Vector3[] p = mesh.vertices, n = mesh.normals;
                int[] t = part.name == "Bones" ? mesh.GetTriangles(0) : mesh.triangles;   // nor are the skulls among the bones
                int wrong = 0;
                var where = new List<string>();
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 face = Vector3.Cross(p[t[i + 1]] - p[t[i]], p[t[i + 2]] - p[t[i]]) * 1e6f;   // in square millimetres: Unity takes the way of anything smaller than a hundred-thousandth to be none
                    if (face.magnitude < 1e-3f || Vector3.Dot(face.normalized, (n[t[i]] + n[t[i + 1]] + n[t[i + 2]]).normalized) > 0.2f) continue;
                    wrong++;
                    if (where.Count < 6) where.Add($"at {p[t[i]]:F4} one looks to {face.normalized:F2}, its corner to {n[t[i]]:F2}");
                }
                Assert.AreEqual(0, wrong, $"{id}/{part.name}: faces turned inside out, of {t.Length / 3}:\n" + string.Join("\n", where));
            }
        }

        // A closed thing holds its volume when all its faces look outwards, and less than none when they look in.
        [TestCase(OakFurniture.FeastTable, 0.155f)]
        [TestCase(OakFurniture.SmallTable, 0.104f)]
        [TestCase(OakFurniture.Bench, 0.046f)]
        [TestCase(Firewood.Id, 0.15f)]
        [TestCase(Box, 0.07f)]
        public void APieceOfWood_IsSolid(string id, float least)
        {
            float volume = 0f;
            foreach (MeshFilter part in Parts(Prefab(id)))
            {
                Vector3[] p = part.sharedMesh.vertices;
                int[] t = part.sharedMesh.triangles;
                for (int i = 0; i < t.Length; i += 3) volume += Vector3.Dot(p[t[i]], Vector3.Cross(p[t[i + 1]], p[t[i + 2]])) / 6f;
            }
            Assert.Greater(volume, least, "cubic metres of wood");
        }

        [Test]
        public void ABench_GoesUnderATable_BetweenItsFeet()
        {
            Assert.Less(OakFurniture.BenchHeight, OakFurniture.TableHeight - 0.2f, "room for knees");
            Assert.Less(OakFurniture.LengthOf(OakFurniture.Bench), OakFurniture.LengthOf(OakFurniture.FeastTable), "it does not stick out at the table's ends");
        }

        [TestCase(Candles.Stick, 1)]
        [TestCase(Candles.Cluster, 7)]
        public void EveryFlame_StandsOnItsWick(string id, int candles)
        {
            Transform piece = Stand(id);
            MeshFilter wax = piece.GetComponentsInChildren<MeshFilter>().First(f => f.name == "Wax"), flames = piece.GetComponentsInChildren<MeshFilter>().First(f => f.name == "Flames");
            var surface = wax.gameObject.AddComponent<MeshCollider>();
            surface.sharedMesh = wax.sharedMesh;
            Physics.SyncTransforms();
            Vector3[] p = flames.sharedMesh.vertices;
            Assert.AreEqual(candles, p.Length / 8, "two cards of four corners for each candle");
            for (int i = 0; i < p.Length; i += 8)
            {
                Vector3 foot = flames.transform.TransformPoint((p[i] + p[i + 3]) * 0.5f);
                Assert.IsTrue(surface.Raycast(new Ray(foot + Vector3.up * 0.03f, Vector3.down), out RaycastHit under, 0.2f), $"flame {i / 8} burns over nothing");
                Assert.AreEqual(foot.y, under.point.y, 0.012f, $"flame {i / 8} and the end of its wick");
            }
            Assert.IsNotNull(piece.Find("Light"), "it lights the room");
        }

        [Test]
        public void TheCandleByEveryFind_IsLight_AndEndsInItsWick()
        {
            GameObject candle = Candles.Build(Candles.Wooden);
            Assert.AreSame(candle, AssetDatabase.LoadAssetAtPath<PropModels>("Assets/Gravelight/Config/PropModels.asset").Candlestick, "the one that the maps use");
            MeshFilter[] parts = candle.GetComponentsInChildren<MeshFilter>();
            Assert.Less(parts.Sum(p => p.sharedMesh.triangles.Length / 3), 4000, "there are dozens of them in a map");
            Bounds all = parts[0].sharedMesh.bounds;
            foreach (MeshFilter p in parts) all.Encapsulate(p.sharedMesh.bounds);
            Assert.AreEqual(0f, all.min.y, 0.001f, "it stands on its foot");
            // The map puts a flame a centimetre down from the very top: there must be nothing up there but the wick.
            Vector3[] top = parts.SelectMany(p => p.sharedMesh.vertices).Where(v => v.y > all.max.y - 0.004f).ToArray();
            Assert.Less(top.Max(v => new Vector2(v.x, v.z).magnitude), 0.004f, "how thick it ends");
        }

        // By its own flame, straight above, a candle's sides are all but unlit. Black wax was what one saw (2026-12-26).
        [Test]
        public void Wax_GlowsAllTheWayDown_AndMostAtItsRim()
        {
            Material wax = Candles.Build(Candles.Wooden).GetComponentsInChildren<Renderer>().First(r => r.name == "Wax").sharedMaterial;
            Assert.IsTrue(wax.IsKeywordEnabled("_EMISSIVE_COLOR_MAP"), "it glows");
            Assert.AreEqual(0f, wax.GetFloat("_EmissiveExposureWeight"), "as bright by night as it is meant to be");
            var picture = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(picture.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(wax.GetTexture("_EmissiveColorMap")))));
                float Bright(int row) => picture.GetPixel(0, row).linear.r * wax.GetColor("_EmissiveColor").r;
                Assert.That(Bright(0), Is.InRange(0.17f, 0.33f), "at its foot: neither darker than the stone it lights nor a lamp");
                Assert.Greater(Bright(picture.height - 1), 2f * Bright(0), "at its rim");
            }
            finally
            {
                Object.DestroyImmediate(picture);
            }
        }

        [TestCaseSource(typeof(WallCloth), nameof(WallCloth.Ids))]
        public void ACloth_LosesInWidthWhatItsFoldsTake(string id)
        {
            Mesh mesh = Prefab(id).transform.Find("Cloth").GetComponent<MeshFilter>().sharedMesh;
            Vector3[] p = mesh.vertices;
            int across = System.Array.FindIndex(p, 1, v => v.x < p[0].x + 0.01f && Mathf.Abs(v.y - p[0].y) > 1e-4f);
            int rows = p.Length / across;
            Assert.AreEqual(p.Length, rows * across, "rows of as many points");
            for (int row = 0; row < rows; row++)
            {
                float wide = 0f;
                // Along the way across alone: the last rows also rise towards the sides of a pointed cloth.
                for (int i = 1; i < across; i++) wide += new Vector2(p[row * across + i].x - p[row * across + i - 1].x, p[row * across + i].z - p[row * across + i - 1].z).magnitude;
                Assert.AreEqual(WallCloth.Wide, wide, 0.01f, $"row {row}");
            }
            Assert.Less(p[(rows - 2) * across + across - 1].x - p[(rows - 2) * across].x, WallCloth.Wide - 0.01f, "it hangs in folds at all");
        }

        [Test]
        public void WhatHangsOnAWall_IsFlatEnoughToBeHungThere_AndSoWillBe()
        {
            foreach (string id in WallCloth.Ids.Concat(HouseShield.Ids))
            {
                Assert.IsTrue(WallHang.IsHung(id), id + " is hung by its name");
                Transform piece = Stand(id);
                piece.position = Vector3.up * 2f;
                Assert.IsTrue(WallHang.Hangs(piece), $"{id} is {ModelFit.LocalBounds(piece, piece.gameObject).size.z:0.000} m deep; at most {WallHang.MaxDepth} m counts as hanging");
            }
            Assert.IsFalse(WallHang.IsHung("feast_table"));
        }

        [Test]
        public void TheArms_LieInsideTheBorderOfEveryCloth()
        {
            foreach (string id in WallCloth.Ids) Assert.Greater(WallCloth.RoomRoundTheArms(id), 0.1f, id);
        }

        [Test]
        public void TheSwordsOfTheTrophy_CrossBehindTheShield_PointsDown()
        {
            GameObject trophy = Prefab(HouseShield.Trophy);
            Bounds shield = trophy.transform.Find("Shield").GetComponent<Renderer>().bounds;
            Bounds left = trophy.transform.Find("Sword_Left").GetComponent<Renderer>().bounds, right = trophy.transform.Find("Sword_Right").GetComponent<Renderer>().bounds;
            foreach (Bounds sword in new[] { left, right })
            {
                Assert.Less(sword.min.x, shield.min.x - 0.1f, "it comes out at one side");
                Assert.Greater(sword.max.x, shield.max.x + 0.1f, "and at the other");
                Assert.Less(sword.size.z, 0.15f, "it lies along the wall");
                Assert.Less(sword.max.z, shield.max.z, "behind the shield");
            }
            Assert.Less(Mathf.Abs(left.center.x + right.center.x), 0.02f, "one is the other's mirror");
        }

        [Test]
        public void TheLogs_LieOnEachOther_InsideTheRack()
        {
            const float sunk = 0.003f, held = 0.008f;   // a log that is wedged between two others comes down slanting
            List<Firewood.Log> logs = Firewood.Stack();
            Assert.Greater(logs.Count, 45, "logs");
            List<Vector2[]> lying = logs.ConvertAll(l => l.Lying());
            var wrong = new List<string>();
            float top = 0f;
            for (int i = 0; i < lying.Count; i++)
            {
                float low = lying[i].Min(p => p.y), side = lying[i].Max(p => Mathf.Abs(p.x));
                top = Mathf.Max(top, lying[i].Max(p => p.y));
                if (low < Firewood.Foot - sunk) wrong.Add($"log {i} is {(Firewood.Foot - low) * 1000f:0} mm inside the rails");
                if (side > Firewood.Wide * 0.5f + sunk) wrong.Add($"log {i} is outside the rack");
                float into = Enumerable.Range(0, lying.Count).Where(j => j != i).Max(j => Overlap(lying[i], lying[j]));
                if (into > sunk) wrong.Add($"log {i} is {into * 1000f:0.0} mm inside another");
                Vector2[] lower = System.Array.ConvertAll(lying[i], p => p + Vector2.down * held);
                if (low > Firewood.Foot + held && !Enumerable.Range(0, lying.Count).Any(j => j != i && Overlap(lower, lying[j]) > 0f)) wrong.Add($"log {i} at {logs[i].At} lies on nothing");
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
            Assert.AreEqual(Firewood.High, top, 0.09f, "how high they are stacked");
        }

        // How far one outline is inside another, metres: the least that would part them. Not more than none when they are apart.
        private static float Overlap(Vector2[] a, Vector2[] b)
        {
            float least = float.MaxValue;
            foreach (Vector2[] of in new[] { a, b })
                for (int i = 0; i < of.Length; i++)
                {
                    Vector2 edge = of[(i + 1) % of.Length] - of[i];
                    Vector2 axis = new Vector2(edge.y, -edge.x).normalized;
                    least = Mathf.Min(least, Mathf.Min(a.Max(p => Vector2.Dot(p, axis)) - b.Min(p => Vector2.Dot(p, axis)), b.Max(p => Vector2.Dot(p, axis)) - a.Min(p => Vector2.Dot(p, axis))));
                    if (least <= 0f) return least;
                }
            return least;
        }
    }
}
