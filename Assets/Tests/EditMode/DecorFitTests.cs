using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.EditorTools;
using Gravelight.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The catalogue's pieces as a map stands them (second pass of the model audit, 2026-12-25): the right way round, of
    /// a size to be used, with shadows of their own shape and flames that shine, and none in another or on thin air. The
    /// chapel's pews had their backs to the altar and seats at 0.75 m, the banner showed the back of its cloth, two chairs
    /// were a child's, the mug was the jug made small, a tomb was three tombs at knee height, the smith's hammers hung
    /// over a bench made for a dwarf, and candle flames were as dull as paint.
    /// </summary>
    public sealed class DecorFitTests
    {
        // What a grown person sits on, metres from the floor, and what they fit between or beside.
        private const float LowestSeat = 0.38f, HighestSeat = 0.55f, NarrowestSeat = 0.38f;
        private const int Slices = 60;

        private DecorCatalog _catalog;
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _catalog = AssetDatabase.LoadAssetAtPath<DecorCatalog>("Assets/Gravelight/Config/DecorCatalog.asset");
            Assume.That(_catalog, Is.Not.Null, "the decor catalogue is written by the map builder");
            _root = new GameObject("DecorFitTest");
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
        }

        // The piece as a map stands it at yaw 0: its front to +Z.
        private Transform Stand(string id)
        {
            Assert.IsTrue(_catalog.TryFind(id, out DecorEntry entry), id + " is not in the catalogue");
            if (entry.Model == null) Assert.Ignore(id + " has no model in this copy of the project");
            return DecorBuilder.Build(_root.transform, new[] { new DecorSpot(id, 0f, 0f, 0f) }, _catalog).Find(id);
        }

        // Every triangle of a piece, corner after corner, in the world.
        private static List<Vector3> Corners(Transform piece, string onlyNamed = null)
        {
            var corners = new List<Vector3>();
            foreach (MeshFilter f in piece.GetComponentsInChildren<MeshFilter>(false))
            {
                if (onlyNamed != null && !f.name.Contains(onlyNamed)) continue;
                Vector3[] at = f.sharedMesh.vertices;
                foreach (int i in f.sharedMesh.triangles) corners.Add(f.transform.TransformPoint(at[i]));
            }
            Assert.IsNotEmpty(corners, $"{piece.name} has no part called '{onlyNamed}'");
            return corners;
        }

        private static Bounds BoundsOf(List<Vector3> points)
        {
            var b = new Bounds(points[0], Vector3.zero);
            foreach (Vector3 p in points) b.Encapsulate(p);
            return b;
        }

        // The seat: the height at which most of the piece faces up, and the middle of that part from back to front.
        private static (float height, float z) Seat(List<Vector3> corners, Bounds b)
        {
            var area = new float[Slices];
            var z = new float[Slices];
            for (int i = 0; i + 2 < corners.Count; i += 3)
            {
                Vector3 n = Vector3.Cross(corners[i + 1] - corners[i], corners[i + 2] - corners[i]);
                if (n.y < 0.85f * n.magnitude) continue;
                Vector3 mid = (corners[i] + corners[i + 1] + corners[i + 2]) / 3f;
                int s = Mathf.Clamp((int)((mid.y - b.min.y) / b.size.y * Slices), 0, Slices - 1);
                area[s] += n.magnitude;
                z[s] += n.magnitude * mid.z;
            }
            int seat = 0;
            for (int s = 1; s < Slices; s++)
                if (area[s] > area[seat]) seat = s;
            Assert.Greater(area[seat], 0f, "nothing of it faces up");
            return (b.min.y + (seat + 0.5f) / Slices * b.size.y, z[seat] / area[seat]);
        }

        [TestCase("chair_plain")]
        [TestCase("chair_wood")]
        [TestCase("chair_medieval")]
        [TestCase("pew")]
        public void ASeat_HasItsBackBehindIt_AndIsOfASizeToSitOn(string id)
        {
            List<Vector3> corners = Corners(Stand(id));
            Bounds b = BoundsOf(corners);
            (float height, float middle) = Seat(corners, b);
            float back = 0f;
            int high = 0;
            foreach (Vector3 p in corners)
            {
                if (p.y < b.min.y + b.size.y * 0.8f) continue;
                back += p.z;
                high++;
            }
            back /= high;

            Assert.Less(back, middle - 0.05f, $"{id} faces backwards: its back stands in front of its seat");
            Assert.That(height, Is.InRange(LowestSeat, HighestSeat), $"{id}'s seat is {height:0.00} m from the floor");
            Assert.GreaterOrEqual(b.size.x, NarrowestSeat, $"{id} is only {b.size.x:0.00} m wide");
        }

        // One set of furniture came painted white or pale blue: by torchlight those pieces shone like a shop's of today.
        [TestCase("chair_plain")]
        [TestCase("stool")]
        [TestCase("cabinet")]
        [TestCase("table_long")]
        public void APalePaintedPiece_IsStainedAsBrownWood(string id)
        {
            Material wood = Stand(id).GetComponentInChildren<MeshRenderer>(false).sharedMaterial;
            Color stain = wood.GetColor("baseColorFactor");
            Vector3 mean = Vector3.zero;
            Color32[] texels = ModelMaterials.Texels((Texture2D)wood.GetTexture("baseColorTexture"));
            foreach (Color32 t in texels)
            {
                Color c = ((Color)t).linear;
                mean += new Vector3(c.r, c.g, c.b);
            }
            mean = Vector3.Scale(mean / texels.Length, (Vector4)stain.linear);

            Assert.Less(Mathf.Max(mean.x, mean.y, mean.z), 0.12f, $"{id} is as pale as {mean}");
            Assert.Greater(mean.x, mean.y * 1.3f, $"{id} is more yellow or blue than brown: {mean}");
            Assert.Greater(mean.y, mean.z * 1.2f, $"{id} is more red than brown: {mean}");
        }

        [Test]
        public void TheWarBanner_ShowsItsPaintedSide()
        {
            // The painted sheet is modelled with one side only, and that is the side it is seen from.
            List<Vector3> cloth = Corners(Stand("war_banner"), "Ghost_of_WAR_Pole_Cloth_MAIN");
            float toTheFront = 0f, all = 0f;
            for (int i = 0; i + 2 < cloth.Count; i += 3)
            {
                Vector3 n = Vector3.Cross(cloth[i + 1] - cloth[i], cloth[i + 2] - cloth[i]);
                toTheFront += Mathf.Max(0f, n.z);
                all += Mathf.Abs(n.z);
            }

            Assert.Greater(toTheFront / all, 0.6f, "most of the banner's painted cloth faces away from its front");
        }

        [Test]
        public void TheMug_IsNotTheJugMadeSmall()
        {
            Mesh mug = Stand("tavern_mug").GetComponentInChildren<MeshFilter>(false).sharedMesh;
            Mesh jug = Stand("jug").GetComponentInChildren<MeshFilter>(false).sharedMesh;
            Assert.AreNotSame(jug, mug);
        }

        // Poly Haven's holders are modelled as large as the real ones; at a third of that their candles were matches.
        [Test]
        public void TheCandleholders_AreOfTheirOwnSize()
        {
            Bounds b = BoundsOf(Corners(Stand("candleholders")));
            Assert.That(b.size.y, Is.InRange(0.7f, 1f));
        }

        [Test]
        public void TheWorkbench_HasItsTopAtWorkingHeight()
        {
            List<Vector3> corners = Corners(Stand("workbench"));
            Assert.That(Seat(corners, BoundsOf(corners)).height, Is.InRange(0.8f, 1f));
        }

        // The file is a row of three tombs, each as long as a man: the whole row was shrunk to the length of one.
        [TestCase("stone_casket")]
        [TestCase("stone_casket_cracked")]
        [TestCase("stone_casket_broken")]
        public void ATomb_IsOneTomb_LongEnoughToLieIn(string id)
        {
            Bounds b = BoundsOf(Corners(Stand(id)));
            Assert.That(b.size.x, Is.InRange(1.9f, 2.5f), "its length, along the wall it stands at");
            Assert.That(b.size.z, Is.InRange(1f, 1.5f), "its breadth");
            Assert.That(b.size.y, Is.InRange(0.9f, 1.4f), "its height");
        }

        [Test]
        public void TheChapelAltar_IsAStoneTableToStandBefore()
        {
            List<Vector3> corners = Corners(Stand("chapel_altar"));
            Bounds b = BoundsOf(corners);
            Assert.That(Seat(corners, b).height, Is.InRange(0.9f, 1.1f), "its top, metres from the floor");
            Assert.That(b.max.y, Is.LessThan(1.12f), "nothing of it stands above its top");
            Assert.That(b.size.x, Is.InRange(1.6f, 2.2f), "its length");
            Assert.That(b.size.z, Is.InRange(0.6f, 1f), "its depth");
        }

        // A model's own glow is given for a scene where 1 is white. White in the manor is brighter than that, so a flame
        // left as it came is a dull patch of paint.
        [TestCase("candelabra", "Candle_Flame")]
        [TestCase("chandelier", "fire")]
        [TestCase("candlestand", "Candle_Flame")]
        [TestCase("lantern_lit", "Candle_Flame")]
        [TestCase("candleholders", "brass_candleholders_flame")]
        [TestCase("forge", "Forge")]
        public void AFlame_IsBrighterThanAWhiteWall(string id, string flame)
        {
            var atmosphere = AssetDatabase.LoadAssetAtPath<AtmosphereConfig>("Assets/Gravelight/Config/AtmosphereConfig.asset");
            Assume.That(atmosphere, Is.Not.Null);
            float white = 1.2f * Mathf.Pow(2f, atmosphere.ExposureEv100);
            float glow = 0f;
            foreach (Renderer r in Stand(id).GetComponentsInChildren<Renderer>(false))
                foreach (Material m in r.sharedMaterials)
                {
                    if (!m.name.StartsWith(flame)) continue;
                    if (m.HasProperty("emissiveFactor")) glow = Mathf.Max(glow, m.GetColor("emissiveFactor").maxColorComponent);
                    // A picture of ours glows by a measure that the exposure leaves alone: 1 is white, whatever white is.
                    else if (m.HasProperty("_EmissiveColor") && m.GetFloat("_EmissiveExposureWeight") == 0f) glow = Mathf.Max(glow, m.GetColor("_EmissiveColor").maxColorComponent * white);
                }

            Assert.GreaterOrEqual(glow, white, $"white is {white:0.0} nits");
        }

        // The candelabra's flames are cards, crossed two and two, but the picture of a flame that they were made for is not in
        // the file: each drew as a plain white block. The candle stand has wicks, and wax painted as if lit from above, and no
        // flames at all; nor has the lantern's candle.
        [TestCase("candelabra", 13)]
        [TestCase("candlestand", 6)]
        [TestCase("lantern_lit", 1)]
        public void EveryCandle_BurnsWithAWholePictureOfAFlame(string id, int candles)
        {
            int cards = 0;
            foreach (MeshFilter f in Stand(id).GetComponentsInChildren<MeshFilter>(false))
            {
                Material flame = f.GetComponent<Renderer>().sharedMaterial;
                if (!ModelMaterials.IsSeeThrough(flame)) continue;
                Assert.IsNotNull(flame.GetTexture("_UnlitColorMap"), "the flames have no picture");
                Vector3[] at = f.sharedMesh.vertices;
                Vector2[] uv = f.sharedMesh.uv;
                Assert.AreEqual(0, at.Length % 4, "every card has four corners");
                for (int c = 0; c < at.Length; c += 4)
                {
                    cards++;
                    var corners = new HashSet<Vector2>();
                    for (int i = c; i < c + 4; i++)
                    {
                        corners.Add(new Vector2(Mathf.Round(uv[i].x), Mathf.Round(uv[i].y)));
                        Assert.Less((uv[i] - new Vector2(Mathf.Round(uv[i].x), Mathf.Round(uv[i].y))).magnitude, 0.01f, "a corner of the card is a corner of the picture");
                        for (int j = c; j < c + 4; j++)
                            if (uv[i].y > uv[j].y + 0.5f) Assert.Greater(f.transform.TransformPoint(at[i]).y, f.transform.TransformPoint(at[j]).y, "the flame stands on its head");
                    }
                    Assert.AreEqual(4, corners.Count, "the card shows the whole picture");
                }
            }
            Assert.AreEqual(candles * 2, cards, "two crossed cards for each candle");
        }

        // They stood balanced on their edges with their handles in the air, and the hatchet was a camper's: black steel with orange grips.
        [TestCase("hatchet")]
        [TestCase("axe_wood")]
        [TestCase("axe_old")]
        public void AnAxeLaidDown_LiesOnItsSide(string id)
        {
            Bounds b = BoundsOf(Corners(Stand(id)));
            Assert.Less(b.size.y / Mathf.Max(b.size.x, b.size.z), 0.2f, $"its height for its length; it is {b.size.y:0.00} m high");
        }

        // The hatchet hung over a stump that had brought its own square of forest floor along.
        [Test]
        public void TheYardsAxe_IsStruckIntoItsBlock()
        {
            DecorSpot[] spots = System.Array.FindAll(ManorDecor.Default(), s => s.Id == "chopping_block" || s.Id == "axe_struck");
            Assert.AreEqual(2, spots.Length, "a block, and an axe in it");
            Transform decor = DecorBuilder.Build(_root.transform, spots, _catalog);
            List<Vector3> block = Corners(decor.Find("chopping_block")), axe = Corners(decor.Find("axe_struck"));
            Vector3 edge = axe[0];
            foreach (Vector3 p in axe) if (p.y < edge.y) edge = p;
            Bounds b = BoundsOf(block);
            float top = float.MinValue;
            foreach (Vector3 p in block) if (Vector3.ProjectOnPlane(p - edge, Vector3.up).magnitude < 0.08f) top = Mathf.Max(top, p.y);

            Assert.That(top - edge.y, Is.InRange(0.015f, 0.05f), "how deep its edge is in the wood, metres");
            Assert.Less(Vector3.ProjectOnPlane(edge - b.center, Vector3.up).magnitude, 0.12f, "how far from the middle of the block, metres");
            Assert.Greater(BoundsOf(axe).max.y - top, 0.25f, "its handle stands up from it, metres");
            Assert.That(b.size.y, Is.InRange(0.35f, 0.6f), "the block's height");
            Assert.Less(Mathf.Max(b.size.x, b.size.z), 0.65f, "the block is a log, with no ground of its own round it");
        }

        // It lay 4 cm over the floor in folds of up to 12 cm, and nothing of it stopped anything: boots sank into it, and
        // blood and knives fell through it and were gone.
        [Test]
        public void ACarpet_LiesFlat_AndCarriesWhatFallsOnIt()
        {
            foreach (DecorSpot s in ManorDecor.Default())
                if (s.Id == "carpet") Assert.AreEqual(0f, s.Position.y, 1e-4f, "it lies on the floor");
            Transform carpet = Stand("carpet");
            Assert.IsTrue(carpet.TryGetComponent(out Collider stop), "nothing of it stops what falls on it");
            Physics.SyncTransforms();
            float carries = stop.bounds.max.y, whole = 0f, over = 0f, under = 0f;
            const float Little = 0.008f;   // the thickness of a knife
            List<Vector3> corners = Corners(carpet);
            for (int i = 0; i + 2 < corners.Count; i += 3)
            {
                float up = Vector3.Cross(corners[i + 1] - corners[i], corners[i + 2] - corners[i]).y, high = (corners[i].y + corners[i + 1].y + corners[i + 2].y) / 3f;
                if (up <= 0f) continue;
                whole += up;
                if (high > carries + Little) over += up;
                if (high < carries - Little) under += up;
            }

            Assert.Less(carries, 0.03f, "a step that nobody feels, metres");
            Assert.Less(over / whole, 0.15f, "how much of it would hide a knife that lies on it");
            Assert.Less(under / whole, 0.15f, "how much of it lies so low that a knife would hang over it");
            Assert.Less(BoundsOf(corners).max.y, carries + 0.012f, "its highest fold, metres: frost lies 12 mm over what carries it, and a fold would come through");
        }

        private static ManorConfig Layout(string map)
        {
            var layout = ScriptableObject.CreateInstance<ManorConfig>();
            if (map == "Undercity") UndercityLayout.Fill(layout);
            return layout;
        }

        // A thing set down on another came to rest on the box round it, which is as high as its highest part.
        [TestCase("Manor")]
        [TestCase("Undercity")]
        public void WhatRestsOnAPiece_TouchesIt(string map)
        {
            ManorConfig layout = Layout(map);
            Transform decor = DecorBuilder.Build(_root.transform, layout.Decor, _catalog);
            var wrong = new List<string>();
            int resting = 0;
            foreach (Collider c in decor.GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (DecorSpot spot in layout.Decor)
            {
                if (!spot.Rest) continue;
                Transform thing = null;
                foreach (Transform t in decor)
                    if (t.name == spot.Id && Vector2.Distance(new Vector2(t.position.x, t.position.z), new Vector2(spot.Position.x, spot.Position.z)) < 0.001f) thing = t;
                if (thing == null) continue;
                resting++;
                float under = 0f;   // the floor
                foreach (MeshFilter f in decor.GetComponentsInChildren<MeshFilter>(false))
                {
                    Bounds b = f.GetComponent<Renderer>().bounds;
                    if (f.transform.IsChildOf(thing) || Mathf.Abs(b.center.x - spot.Position.x) > b.extents.x || Mathf.Abs(b.center.z - spot.Position.z) > b.extents.z) continue;
                    if (IsResting(layout, f.transform, decor)) continue;
                    var probe = f.gameObject.AddComponent<MeshCollider>();
                    probe.sharedMesh = f.sharedMesh;
                    Physics.SyncTransforms();
                    if (probe.Raycast(new Ray(new Vector3(spot.Position.x, 2.4f, spot.Position.z), Vector3.down), out RaycastHit hit, 2.5f)) under = Mathf.Max(under, hit.point.y);
                    Object.DestroyImmediate(probe);
                }
                if (Mathf.Abs(thing.position.y - under) > 0.02f) wrong.Add($"{spot.Id} at {spot.Position} is {thing.position.y:0.00} m up, over a surface at {under:0.00} m");
            }
            Object.DestroyImmediate(layout);
            if (map == "Manor") Assert.Greater(resting, 0, "nothing rests on anything");
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        private static bool IsResting(ManorConfig layout, Transform part, Transform decor)
        {
            while (part.parent != decor) part = part.parent;
            foreach (DecorSpot s in layout.Decor)
                if (s.Rest && s.Id == part.name && Mathf.Abs(s.Position.x - part.position.x) < 0.001f && Mathf.Abs(s.Position.z - part.position.z) < 0.001f) return true;
            return false;
        }

        // How far two pieces may reach into each other: their boxes are square and they are not.
        private const float Touching = 0.08f;

        [TestCase("Manor")]
        [TestCase("Undercity")]
        public void NoPieceStandsInAnother(string map)
        {
            ManorConfig layout = Layout(map);
            Transform decor = DecorBuilder.Build(_root.transform, layout.Decor, _catalog);
            var boxes = new List<BoxCollider>();
            foreach (Transform t in decor)
                if (t.TryGetComponent(out BoxCollider box)) boxes.Add(box);
            var wrong = new List<string>();
            for (int i = 0; i < boxes.Count; i++)
                for (int j = i + 1; j < boxes.Count; j++)
                {
                    float deep = Overlap(boxes[i], boxes[j]);
                    bool seated = boxes[i].name.StartsWith("chair") != boxes[j].name.StartsWith("chair");   // a chair goes in under its table
                    if (deep > (seated ? 0.35f : Touching)) wrong.Add($"{boxes[i].name} at {boxes[i].transform.position} and {boxes[j].name} at {boxes[j].transform.position} share {deep:0.00} m");
                }
            Object.DestroyImmediate(layout);
            Assert.Greater(boxes.Count, 10);
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        // How deep two upright boxes reach into each other, seen from above (0 = not at all, or one is over the other).
        private static float Overlap(BoxCollider a, BoxCollider b)
        {
            Transform ta = a.transform, tb = b.transform;
            float ay = ta.position.y + a.center.y, by = tb.position.y + b.center.y;
            if (Mathf.Abs(ay - by) >= (a.size.y + b.size.y) * 0.5f - 0.02f) return 0f;
            Vector3 apart = tb.TransformPoint(b.center) - ta.TransformPoint(a.center);
            float least = float.MaxValue;
            foreach (Vector3 axis in new[] { ta.right, ta.forward, tb.right, tb.forward })
            {
                float reach = Mathf.Abs(Vector3.Dot(ta.right, axis)) * a.size.x * 0.5f + Mathf.Abs(Vector3.Dot(ta.forward, axis)) * a.size.z * 0.5f
                    + Mathf.Abs(Vector3.Dot(tb.right, axis)) * b.size.x * 0.5f + Mathf.Abs(Vector3.Dot(tb.forward, axis)) * b.size.z * 0.5f;
                least = Mathf.Min(least, reach - Mathf.Abs(Vector3.Dot(apart, axis)));
            }
            return Mathf.Max(0f, least);
        }

        // The renderer draws a see-through material's shadow as if it were solid: a cobweb threw that of a board.
        [Test]
        public void NothingSeeThrough_CastsAShadow()
        {
            var wrong = new List<string>();
            int seeThrough = 0;
            foreach (DecorEntry entry in _catalog.Entries)
            {
                if (entry.Model == null) continue;
                foreach (Renderer r in Stand(entry.Id).GetComponentsInChildren<Renderer>(false))
                    foreach (Material m in r.sharedMaterials)
                    {
                        if (!ModelMaterials.IsSeeThrough(m)) continue;
                        seeThrough++;
                        if (r.shadowCastingMode != ShadowCastingMode.Off && m.GetShaderPassEnabled("ShadowCaster")) wrong.Add($"{entry.Id}: '{m.name}' on {r.name}");
                    }
            }
            Assert.Greater(seeThrough, 0, "no piece has anything see-through");
            Assert.IsEmpty(wrong, "these throw the shadow of a solid sheet:\n" + string.Join("\n", wrong));
        }
    }
}
