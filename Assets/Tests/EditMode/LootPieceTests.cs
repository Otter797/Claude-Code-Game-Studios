using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravelight.Config;
using Gravelight.EditorTools;
using Gravelight.Game;
using Gravelight.Loot;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The things loot is taken from, as the game's own loot config builds them: what stands or lies on what, and that none
    /// of the first build's plain shapes is left to see (a ball for a hint, a brick for a note).
    /// </summary>
    public class LootPieceTests
    {
        // Two things touch when they are this close, metres; a cord drawn tight over planks bridges hollows this deep.
        private const float Touching = 0.006f, Hollow = 0.012f;
        // The strongbox: how high its boards end, and how wide and deep it is between them, metres.
        private const float BoxRim = 0.73f, BoxWithin = 0.88f, BoxDeep = 0.42f;
        // How high the board is that the coffer's lid lies on, and how far behind the coffer's middle the lid turns, metres.
        private const float CofferBoard = 0.6f, CofferHinge = -0.253f;
        // Two rays that end this close together end at the same thing, metres.
        private const float SamePlace = 0.001f;
        // Where the eyes of who stands in front of a thing are: this high, and this far from its front, metres.
        private const float EyeHeight = 1.65f, EyeAway = 1f;
        // How far behind a loot spot the timbers of the wall it stands at are, metres: the seal's and the skulls' in the manor.
        private const float SealWall = 0.05f, SkullsWall = 0.5f;
        private static readonly Vector3 SpotAt = new Vector3(3f, 0f, -2f), NoteAt = new Vector3(5f, 0f, 1f);

        private readonly List<Object> _made = new List<Object>();
        private Transform _parent;
        private LootConfig _game;

        [SetUp]
        public void SetUp()
        {
            _game = AssetDatabase.LoadAssetAtPath<LootConfig>("Assets/Gravelight/Config/LootConfig.asset");
            Assume.That(_game != null, "the game has a loot config");
            _parent = Made(new GameObject("Loot")).transform;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _made.Count - 1; i >= 0; i--)
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            _made.Clear();
        }

        private T Made<T>(T made) where T : Object
        {
            _made.Add(made);
            return made;
        }

        private Transform Build(LootKind kind, string name, float yaw)
        {
            LootBuilder.Build(_parent, new[] { new LootSpot(kind, name, SpotAt, yaw, false, NoteAt) }, _game, null, Vector3.zero, 4f, true);
            Transform spot = _parent.Find(name);
            Assert.IsNotNull(spot, "the spot was built");
            return spot;
        }

        // The model's own surfaces, for rays to meet.
        private static List<MeshCollider> Solid(Transform model)
        {
            var solid = new List<MeshCollider>();
            foreach (MeshFilter part in model.GetComponentsInChildren<MeshFilter>())
            {
                if (part.sharedMesh == null || !part.GetComponent<Renderer>().enabled) continue;
                var c = part.gameObject.AddComponent<MeshCollider>();
                c.sharedMesh = part.sharedMesh;
                solid.Add(c);
            }
            Physics.SyncTransforms();
            return solid;
        }

        private static float? Meets(List<MeshCollider> solid, Vector3 from, Vector3 along, float reach)
        {
            float? nearest = null;
            foreach (MeshCollider c in solid)
                if (c.Raycast(new Ray(from, along), out RaycastHit hit, reach) && (!nearest.HasValue || hit.distance < nearest.Value)) nearest = hit.distance;
            return nearest;
        }

        // Where all that is drawn of a thing is.
        private static List<Vector3> Points(Transform model)
        {
            var points = new List<Vector3>();
            foreach (MeshFilter part in model.GetComponentsInChildren<MeshFilter>())
                if (part.GetComponent<Renderer>().enabled)
                    foreach (Vector3 p in part.sharedMesh.vertices) points.Add(part.transform.TransformPoint(p));
            return points;
        }

        private static float Top(Transform model)
        {
            float top = float.MinValue;
            foreach (Vector3 p in Points(model)) top = Mathf.Max(top, p.y);
            return top;
        }

        private static Transform Named(Transform under, string name)
        {
            foreach (Transform t in under.GetComponentsInChildren<Transform>())
                if (t.name == name) return t;
            return null;
        }

        // How far the foot of a thing is above what it stands on, and how far any of it is inside that, metres.
        private static (float gap, float sunk) Seat(List<Vector3> thing, List<MeshCollider> ground)
        {
            float foot = float.MaxValue, gap = float.MaxValue, sunk = 0f;
            foreach (Vector3 p in thing) foot = Mathf.Min(foot, p.y);
            foreach (Vector3 p in thing)
            {
                float? down = Meets(ground, new Vector3(p.x, 2f, p.z), Vector3.down, 2f);
                if (!down.HasValue) continue;
                float over = p.y - (2f - down.Value);
                sunk = Mathf.Max(sunk, -over);
                if (p.y < foot + 0.01f) gap = Mathf.Min(gap, over);
            }
            return (gap, sunk);
        }

        private static bool IsPlainShape(Renderer r) =>
            r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null && AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith("Library/");

        // The box hung in the air above the pedestal: it was set down as high as the scrolls at the pedestal's sides, not on what lies
        // between them.
        [TestCase(LootKind.PuzzleBox, "Box", 0f, false)]
        [TestCase(LootKind.PuzzleBox, "Box", 90f, false)]
        [TestCase(LootKind.PuzzleBox, "Bowl", 0f, true)]
        [TestCase(LootKind.PuzzleBox, "Lid", 90f, true)]
        [TestCase(LootKind.CursedRelic, "Relic", 0f, false)]
        public void WhatStandsOnAnother_RestsOnIt(LootKind kind, string thing, float yaw, bool opened)
        {
            Transform spot = Build(kind, kind.ToString(), yaw), visual = spot.Find("Visual");
            Assume.That(visual.Find("Model") != null, "the game has the models");
            if (opened) spot.GetComponent<LootInteractable>().ShowOpened();
            Transform on = Named(visual, thing);
            Assert.IsNotNull(on, "there is a " + thing);

            (float gap, float sunk) = Seat(Points(on), Solid(visual.Find("Model")));

            Assert.Less(gap, Touching, "how far its foot is above what it stands on, metres");
            Assert.Less(sunk, Touching, "how far any of it is inside that, metres");
        }

        // It stood open, its lid beside it, while the prompt asked to open it; and once it was solved nothing about it changed.
        [TestCase(0f)]
        [TestCase(90f)]
        public void ThePuzzleBox_IsShutUntilItIsSolved_ThenItsLidIsOff(float yaw)
        {
            Assume.That(_game.PuzzleBoxModel != null, "the game has the puzzle box");
            Transform spot = Build(LootKind.PuzzleBox, "Puzzle box", yaw), visual = spot.Find("Visual"), bowl = Named(visual, "Bowl"), lid = Named(visual, "Lid");
            Assert.IsTrue(bowl != null && lid != null, "the box has a lid that comes off");
            List<MeshCollider> under = Solid(bowl), over = Solid(lid);

            Assert.AreEqual(0f, OpenShare(bowl, under, over), "how much of the shut box one sees into from above");
            (float gap, float sunk) = Seat(Points(lid), under);
            Assert.Less(gap, 0.001f, "how far the lid is above the bowl, metres");
            Assert.Less(sunk, 0.001f, "how far any of the lid is inside the bowl's clay, metres");

            spot.GetComponent<LootInteractable>().ShowOpened();
            Physics.SyncTransforms();
            Assert.Greater(OpenShare(bowl, under, over), 0.9f, "how much of the opened box one sees into from above");
            Assert.IsTrue(lid.GetComponent<Renderer>().enabled && lid.gameObject.activeInHierarchy, "its lid lies beside it");
        }

        // When a raid begins it gets a lid with rings to turn. That lies on the bowl as the plain one did, and each ring shows its sun when it was not turned.
        [TestCase(0f)]
        [TestCase(90f)]
        public void TheRingsOfThePuzzleBox_LieOnItsBowl_AndOnlyTheSunIsRed(float yaw)
        {
            Assume.That(_game.PuzzleBoxModel != null && _game.PuzzleRingsModel != null, "the game has the puzzle box and its rings");
            Transform spot = Build(LootKind.PuzzleBox, "Puzzle box", yaw), visual = spot.Find("Visual"), bowl = Named(visual, "Bowl");
            List<MeshCollider> under = Solid(bowl);
            spot.GetComponent<LootInteractable>().Ready(_game);
            Physics.SyncTransforms();

            Transform rim = Named(visual, "Rim");
            Assert.IsNotNull(rim, "it has them");
            Assert.IsFalse(Named(visual, "Lid").GetComponent<Renderer>().enabled, "the plain lid is not seen any more");
            List<MeshCollider> over = Solid(rim);
            over.AddRange(Solid(Named(visual, "Stones")));   // one of them is in the middle of it
            Assert.AreEqual(0f, OpenShare(bowl, under, over), "how much of the shut box one sees into from above");
            List<Vector3> lid = Points(rim);
            lid.AddRange(Points(Named(visual, "Inside")));   // its plate, which lies on the edge of the bowl
            (float gap, float sunk) = Seat(lid, under);
            Assert.Less(gap, 0.001f, "how far it is above the bowl, metres");
            Assert.Less(sunk, 0.001f, "how far any of it is inside the bowl's clay, metres");
            Assert.Greater(Vector3.Dot(visual.GetComponent<PuzzleRig>().Frame.forward, -spot.forward), 0.99f, "the mark is on the far side");

            for (int ring = 0; ring < PuzzleRig.Rings; ring++)
                for (int sign = 0; sign < PuzzleRig.Signs; sign++)
                {
                    // Beside the sign, on its own ground.
                    Vector3 at = Quaternion.AngleAxis(13f - sign * PuzzleRig.Step, Vector3.up) * Vector3.forward * (PuzzleRig.Faces[ring].outer - 0.003f);
                    Color32 ground = Gravelight.EditorTools.PuzzleLid.At(at.x / 0.16f + 0.5f, at.z / 0.16f + 0.5f).colour;
                    Assert.AreEqual(sign == 0, ground.r > 2 * Mathf.Max(ground.g, ground.b), $"ring {ring + 1}, sign {sign}: {ground}");
                }
        }

        // Of looks straight down into a bowl, the share that no lid stops.
        private static float OpenShare(Transform bowl, List<MeshCollider> under, List<MeshCollider> over)
        {
            Bounds mouth = bowl.GetComponent<Renderer>().bounds;
            int looks = 0, open = 0;
            for (float x = -0.5f; x <= 0.5f; x += 0.1f)
                for (float z = -0.5f; z <= 0.5f; z += 0.1f)
                {
                    var from = new Vector3(mouth.center.x + x * mouth.extents.x, mouth.max.y + 0.5f, mouth.center.z + z * mouth.extents.z);
                    looks++;
                    if (Meets(under, from, Vector3.down, 1f).HasValue && !Meets(over, from, Vector3.down, 1f).HasValue) open++;
                }
            return open / (float)looks;
        }

        // The altar went on holding it after it had been taken.
        [Test]
        public void ATakenRelic_IsGoneFromItsAltar()
        {
            Transform spot = Build(LootKind.CursedRelic, "Cursed relic", 0f), visual = spot.Find("Visual");
            Assume.That(visual.Find("Model") != null, "the game has the altar");
            float altar = Top(visual.Find("Model"));
            Assert.Greater(Top(visual), altar + 0.2f, "it stands there to be taken");

            spot.GetComponent<LootInteractable>().ShowOpened();

            Assert.AreEqual(altar, Top(visual), 0.001f, "the highest of what is left is the altar's own top");
        }

        // It was as shut after its trap was drawn as before, with all four cords as tight.
        [Test]
        public void ThePurse_IsAsItsRigTakesItToBe()
        {
            // The rig keeps the bag out of the body, and the hand on it, by its own idea of how large that is.
            Assert.IsNotNull(_game.PurseModel, "the game has a model of it");
            Vector3[] Places(string part)
            {
                Transform t = _game.PurseModel.transform.Find(part);
                Assert.IsNotNull(t, $"it has a part {part}");
                Quaternion turned = Quaternion.AngleAxis(180f, Vector3.up);   // it is made facing +Z, and hangs facing who stands behind the sleeper
                return System.Array.ConvertAll(t.GetComponent<MeshFilter>().sharedMesh.vertices, p => turned * t.TransformPoint(p));
            }
            foreach (Vector3 place in Places(PurseRig.Bag))
            {
                float below = -PurseRig.NeckAt - place.y;
                if (below > 0.012f) Assert.That(PurseRig.Off(place), Is.InRange(below > 0.045f ? -0.004f : -0.01f, 0.004f), $"the leather at {place:F3}, metres");   // higher up it is drawn into folds
            }
            Assert.AreEqual(-PurseRig.Long, Places(PurseRig.Bag).Min(p => p.y), 0.002f, "how low it hangs, metres");
            Assert.AreEqual(PurseRig.StrapHigh, Places(PurseRig.Strap).Max(p => p.y), 0.01f, "how high the strap goes over the belt, metres");
            Assert.Greater(Places(PurseRig.Strap).Max(p => p.z), -0.0005f, "its back is where the belt is, metres");
            // Cut through, the cord is in two: what is left on the ring ends where what goes with the bag began.
            Assert.AreEqual(-PurseRig.CutAt, Places(PurseRig.Stub).Min(p => p.y), 0.002f);
            Assert.AreEqual(-PurseRig.CutAt, Places(PurseRig.Cords).Max(p => p.y), 0.002f);
            Assert.Less(Places(PurseRig.Cords).Min(p => p.y), -PurseRig.NeckAt + 0.004f, "the cord goes down to the neck");
            foreach (string part in new[] { PurseRig.Rivets, PurseRig.Ring, PurseRig.Ends, PurseRig.Wound }) Assert.IsNotEmpty(Places(part));
            Assert.IsNotNull(_game.PurseBlade, "and there is a dagger for its cord");
        }

        [TestCase(0f)]
        [TestCase(90f)]
        public void ADisarmedCoffer_HasItsCordsCut_AndItsLidUp(float yaw)
        {
            Assume.That(_game.TrapChestModel != null, "the game has a coffer");
            Transform spot = Build(LootKind.TrappedChest, "Trapped coffer", yaw), visual = spot.Find("Visual");
            float Ahead()
            {
                float ahead = float.MinValue;
                foreach (Vector3 p in Points(visual)) ahead = Mathf.Max(ahead, spot.InverseTransformPoint(p).z);
                return ahead;
            }
            int Cords()
            {
                int cords = 0;
                foreach (MeshFilter part in visual.GetComponentsInChildren<MeshFilter>())
                    if (part.name == "Cord" || part.sharedMesh.name == "Cylinder") cords++;
                return cords;
            }
            float shut = Top(visual), front = Ahead();
            Assert.AreEqual(4, Cords(), "the trap has four cords");

            spot.GetComponent<LootInteractable>().ShowOpened();

            Assert.AreEqual(0, Cords(), "cords still tied across it");
            Assert.Greater(Top(visual) - shut, 0.15f, "how much higher its lid stands than it did, metres");
            Assert.Less(Ahead(), front + 0.001f, "it opens away from who stands in front of it");
        }

        // The downloaded chest is shut for good: a board closes its body under the lid, and the lid is a block.
        [Test]
        public void AnOpenedCoffer_HasAnInside_AndIsNotSeenThrough()
        {
            Assume.That(_game.TrapChestModel != null, "the game has a coffer");
            Transform spot = Build(LootKind.TrappedChest, "Trapped coffer", 90f), visual = spot.Find("Visual");
            spot.GetComponent<LootInteractable>().ShowOpened();
            Transform lid = Named(visual, "Lid");
            Assert.IsNotNull(lid, "the coffer has a lid that opens");
            bool backs = Physics.queriesHitBackfaces;
            // Its boards have no faces on their inside. They are drawn from both sides, or else are not there to be seen.
            Physics.queriesHitBackfaces = lid.GetComponent<Renderer>().sharedMaterial.IsKeywordEnabled("_DOUBLESIDED_ON");
            try
            {
                List<MeshCollider> solid = Solid(visual);
                int looks = 0, stopped = 0, through = 0;
                foreach ((Vector3 eye, Vector3 look) in LooksIntoTheCoffer())
                {
                    float? met = Meets(solid, spot.TransformPoint(eye), spot.TransformDirection(look.normalized), 5f);
                    looks++;
                    if (!met.HasValue) through++;
                    else if (met.Value < look.magnitude + 0.03f) stopped++;
                }
                Assert.AreEqual(0, through, $"of {looks} looks into the open coffer, how many go right through it");
                Assert.AreEqual(0, stopped, $"of {looks} looks into the open coffer, how many end at the way in");
            }
            finally
            {
                Physics.queriesHitBackfaces = backs;
            }
        }

        // From where people stand about an open coffer, in through its way in (which is as high as its board) and at the inside
        // of its lid, which stands up behind.
        private static IEnumerable<(Vector3 eye, Vector3 look)> LooksIntoTheCoffer()
        {
            foreach (Vector3 eye in new[] { new Vector3(0f, EyeHeight, 0.35f + EyeAway), new Vector3(-0.7f, EyeHeight, 0.9f), new Vector3(0.7f, EyeHeight, 0.9f), new Vector3(0f, EyeHeight, 0.6f) })
                for (float x = -0.3f; x <= 0.3f; x += 0.1f)
                {
                    for (float z = -0.12f; z <= 0.12f; z += 0.04f) yield return (eye, new Vector3(x, CofferBoard, z) - eye);
                    for (float y = CofferBoard + 0.08f; y <= CofferBoard + 0.4f; y += 0.08f) yield return (eye, new Vector3(x, y, CofferHinge) - eye);
                }
        }

        [Test]
        public void AnOpenedCoffer_IsLined_AndShowsNoneOfItsOutsideFromBehind()
        {
            Assume.That(_game.TrapChestModel != null, "the game has a coffer");
            Transform spot = Build(LootKind.TrappedChest, "Trapped coffer", 90f);
            spot.GetComponent<LootInteractable>().ShowOpened();
            bool backs = Physics.queriesHitBackfaces;
            try
            {
                List<MeshCollider> solid = Solid(spot.Find("Visual"));
                int looks = 0, behind = 0;
                foreach ((Vector3 eye, Vector3 look) in LooksIntoTheCoffer())
                {
                    Vector3 from = spot.TransformPoint(eye), along = spot.TransformDirection(look.normalized);
                    Physics.queriesHitBackfaces = true;
                    float? first = Meets(solid, from, along, 5f);
                    Physics.queriesHitBackfaces = false;
                    float? facing = Meets(solid, from, along, 5f);
                    looks++;
                    if (first.HasValue && (!facing.HasValue || facing.Value - first.Value > SamePlace)) behind++;
                }
                Assert.AreEqual(0, behind, $"of {looks} looks into the open coffer, how many end at the back of something, with the painted straps and bolts of its outside on it");
            }
            finally
            {
                Physics.queriesHitBackfaces = backs;
            }
        }

        // They hung in front of it: they were put as far out as the coffer's foot, which reaches further than the wood above it.
        [TestCase(0f)]
        [TestCase(90f)]
        public void TheTrapsCords_LieOnTheCoffersFront_AndAreDyedNotLit(float yaw)
        {
            Assume.That(_game.TrapChestModel != null, "the game has a coffer");
            Transform visual = Build(LootKind.TrappedChest, "Trapped coffer", yaw).Find("Visual");
            List<MeshCollider> coffer = Solid(visual.Find("Model"));
            var block = new MaterialPropertyBlock();
            int cords = 0;
            foreach (MeshFilter part in visual.GetComponentsInChildren<MeshFilter>())
            {
                if (part.name != "Cord" && part.sharedMesh.name != "Cylinder") continue;
                cords++;
                float thick = part.sharedMesh.bounds.size.x * part.transform.lossyScale.x;
                float? back = Meets(coffer, part.transform.position, -visual.forward, 1f);
                Assert.IsTrue(back.HasValue, "the coffer is behind the cord");
                Assert.Less(back.Value, thick * 0.5f + Hollow, "how far the cord's middle is in front of the wood, metres");
                Assert.IsFalse(Meets(coffer, part.transform.position, visual.forward, 1f).HasValue, "nothing of the coffer is in front of it");
                part.GetComponent<Renderer>().GetPropertyBlock(block);
                Assert.Less(block.GetColor("_BaseColor").maxColorComponent, 0.7f, "cloth takes light in: at full strength its colour looked like a lit tube");
            }
            Assert.AreEqual(4, cords, "the trap has four cords");
        }

        [TestCase(LootKind.Safe, "Strongbox")]
        [TestCase(LootKind.TrappedChest, "Trapped coffer")]
        [TestCase(LootKind.HiddenMechanism, "Portrait")]
        [TestCase(LootKind.HiddenMechanism, "Bookshelf")]
        [TestCase(LootKind.HiddenMechanism, "Old tapestry")]
        [TestCase(LootKind.HiddenMechanism, "Loose stones")]
        [TestCase(LootKind.AlchemistSeal, "Alchemist's seal")]
        [TestCase(LootKind.RitualSkulls, "Ritual skulls")]
        [TestCase(LootKind.PuzzleBox, "Puzzle box")]
        [TestCase(LootKind.Winch, "Winch")]
        [TestCase(LootKind.RuneVault, "Warded vault")]
        [TestCase(LootKind.CursedRelic, "Cursed relic")]
        public void TheHint_IsASparkOnTheThing_NotABallInTheAir(LootKind kind, string name)
        {
            Transform spot = Build(kind, name, 90f);
            var glint = spot.Find("Glint").GetComponent<Renderer>();
            var shown = new Bounds();
            bool any = false;
            foreach (Renderer r in spot.Find("Visual").GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                if (any) shown.Encapsulate(r.bounds);
                else shown = r.bounds;
                any = true;
            }

            Assert.AreNotEqual("Sphere", glint.GetComponent<MeshFilter>().sharedMesh.name, "a plain ball");
            Assert.AreEqual("HDRP/Unlit", glint.sharedMaterial.shader.name, "it shines, it is not lit");
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, glint.shadowCastingMode);
            List<MeshCollider> thing = Solid(spot.Find("Visual"));
            Assert.IsTrue(Meets(thing, glint.transform.position, -spot.forward, 0.06f).HasValue, "it is on the thing: some of it is right behind the spark");
            Assert.That(glint.transform.position.y, Is.InRange(0.15f, 1.6f), "where eyes find it");
            Vector3 eye = spot.TransformPoint(new Vector3(0f, EyeHeight, spot.InverseTransformPoint(shown.ClosestPoint(spot.position + spot.forward * 5f)).z + EyeAway));
            Vector3 look = eye - glint.transform.position;
            Assert.IsFalse(Meets(thing, glint.transform.position, look.normalized, look.magnitude).HasValue, "nothing of the thing is between it and the eyes of who stands in front");
        }

        // It was drawn inside out once: only its shadow was seen.
        [Test]
        public void TheRingRoundTheStrongboxsDial_StandsOutOfItsPlate()
        {
            Assume.That(_game.SafeModel != null, "the game has the strongbox");
            Transform spot = Build(LootKind.Safe, "Strongbox", 90f), visual = spot.Find("Visual"), dial = Named(visual, Strongbox.DialName);
            List<MeshCollider> solid = Solid(visual);
            const float before = 0.3f;
            for (int i = 0; i < 12; i++)
            {
                Vector3 way = Quaternion.AngleAxis(15f + 30f * i, spot.forward) * spot.up;   // between them is the pointer
                float? met = Meets(solid, dial.position + way * (Strongbox.DialRadius + 0.0057f) + spot.forward * before, -spot.forward, 1f);
                Assert.IsTrue(met.HasValue, "something is there");
                Assert.That(before - met.Value, Is.InRange(0.008f, 0.012f), $"how far the ring stands off the plate, metres, {15 + 30 * i} degrees round");
            }
        }

        // The photograph was once taken of the box as it had been before.
        [Test]
        public void TheRingRoundTheStrongboxsDial_IsOnItsPhotographToo()
        {
            var picture = new Texture2D(2, 2);
            Assert.IsTrue(picture.LoadImage(File.ReadAllBytes(LockPictures.FrontPath)), "the photograph");
            // The light comes from the top left: there the ring's rounded shoulder throws it toward one, and is brighter than the plate beside it.
            float Bright(float reach) => Enumerable.Range(10, 60).Average(degrees =>
            {
                float round = -degrees * Mathf.Deg2Rad;
                Vector2 at = new Vector2(Mathf.Sin(round), Mathf.Cos(round)) * (reach * SafeLockView.PerMetre) / SafeLockView.FrontSize;
                return picture.GetPixelBilinear(0.5f + at.x, 0.5f + at.y).grayscale;
            });
            float shoulder = Bright(Strongbox.DialRadius + 0.0068f), plate = Bright(Strongbox.DialRadius + 0.0155f);
            Object.DestroyImmediate(picture);
            Assert.Greater(shoulder, plate * 1.3f, "how bright the ring's shoulder is, and beside it the plate");
        }

        // A steel safe stood there before, a shell with outsides only: once its door was open, the wall behind it was seen through it.
        [Test]
        public void AnOpenedStrongbox_HasAnInside_AndIsNotSeenThrough()
        {
            Assume.That(_game.SafeModel != null, "the game has the strongbox");
            Transform spot = Build(LootKind.Safe, "Strongbox", 90f), visual = spot.Find("Visual"), body = Named(visual, "Body"), lid = Named(visual, LootInteractable.LidName);
            Assert.IsTrue(body != null && lid != null, "it has a lid that opens");
            Vector3 stood = body.position, hinge = spot.InverseTransformPoint(lid.position);
            Quaternion turned = body.rotation;
            float shut = Top(visual);
            spot.GetComponent<LootInteractable>().ShowOpened();

            Assert.Less(Vector3.Distance(stood, body.position) + Quaternion.Angle(turned, body.rotation), 0.001f, "the box itself stays where it was");
            Assert.Greater(Top(visual) - shut, 0.4f, "how much higher its lid stands than it did, metres");
            List<MeshCollider> solid = Solid(visual);
            int looks = 0, stopped = 0, through = 0, inside = 0;
            float middle = hinge.z + 0.26f;   // of the box: its hinge runs along its back
            // The last stands as near as one gets to it: from there one looks down to its floor.
            foreach (Vector3 eye in new[] { new Vector3(0f, EyeHeight, 1.2f), new Vector3(-0.8f, EyeHeight, 1f), new Vector3(0.8f, EyeHeight, 1f), new Vector3(0f, EyeHeight, 0.72f) })
                for (float x = -0.45f; x <= 0.45f; x += 0.1f)
                    for (float z = -0.45f; z <= 0.45f; z += 0.1f)
                    {
                        // Through its mouth, and on as far as its floor.
                        Vector3 look = new Vector3(x * BoxWithin, BoxRim, middle + z * BoxDeep) - eye;
                        looks++;
                        float? met = Meets(solid, spot.TransformPoint(eye), spot.TransformDirection(look.normalized), 5f);
                        if (!met.HasValue) through++;
                        else if (met.Value < look.magnitude - 0.05f) stopped++;
                        else if (met.Value > look.magnitude + 0.1f) inside++;
                    }
            Assert.AreEqual(0, through, $"of {looks} looks into the open strongbox, how many go right through it");
            Assert.AreEqual(0, stopped, $"of {looks} looks into the open strongbox, how many end at something before its mouth");
            Assert.Greater(inside, looks / 2, $"of {looks} looks into the open strongbox, how many go down into it");
        }

        // The block that one walks into was that of a safe 1.1 m high: over a chest there would be a wall that nobody sees.
        [Test]
        public void WhatStopsOneAtTheStrongbox_IsTheStrongbox_AsItIsMade()
        {
            Assume.That(_game.SafeModel != null, "the game has the strongbox");
            Transform visual = Build(LootKind.Safe, "Strongbox", 180f).Find("Visual"), model = visual.Find("Model");
            Bounds seen = ModelFit.LocalBounds(visual, model.gameObject);
            Collider[] blocks = visual.GetComponentsInChildren<Collider>();

            Assert.AreEqual(1, blocks.Length, "one block");
            Assert.Less(Vector3.Distance(blocks[0].transform.localPosition, seen.center) + Vector3.Distance(blocks[0].transform.localScale, seen.size), 0.002f, "it is where the strongbox is, and as large");
            Assert.AreEqual(1f, model.localScale.y, 0.002f, "neither shrunk nor stretched");
            Assert.AreEqual(0f, seen.min.y, 0.001f, "it stands on the floor");
        }

        // The lock that is worked on the screen is the one of the box: its dial is marked, and its pins are drilled, for these numbers.
        [Test]
        public void TheStrongboxsLock_IsShownAsItIsBuilt()
        {
            Assume.That(_game.SafeModel != null, "the game has the strongbox");
            Assert.AreEqual(Strongbox.DialNumbers, _game.SafeDialSize, "the numbers on its dial");
            Assert.AreEqual(Strongbox.Pins, _game.SafeNumbers, "the pins in its plate");
            foreach ((Sprite shown, string path) in new[] { (_game.SafeFront, LockPictures.FrontPath), (_game.SafeDial, LockPictures.DialPath), (_game.SafeHandle, LockPictures.HandlePath), (_game.SafeShadow, LockPictures.ShadowPath) })
                Assert.AreEqual(path, AssetDatabase.GetAssetPath(shown), "the picture it is shown with");
        }

        // Both of its cases turned about the middle of the two when it opened: half of it went a metre into the wall behind it, and
        // the rest over the candle in front of it.
        [TestCase(0f)]
        [TestCase(-90f)]
        public void AnOpenedBookshelf_StandsInTheRoom_NotInItsWall_NorOnItsCandle(float yaw)
        {
            Assume.That(_game.BookshelfModel != null, "the game has the bookcase");
            Transform spot = Build(LootKind.HiddenMechanism, "Bookshelf", yaw), visual = spot.Find("Visual");
            Bounds shut = ModelFit.ShownBounds(spot, visual.gameObject);
            spot.GetComponent<LootInteractable>().ShowOpened();
            Bounds open = ModelFit.ShownBounds(spot, visual.gameObject);

            Assert.Greater(open.max.z - shut.max.z, 0.8f, "how much further into the room it stands than it did, metres");
            Assert.Less(shut.min.z - open.min.z, 0.01f, "how far it goes into its wall, metres");
            Assert.Greater(Near(visual, ManorLighting.CandleSpot(new LootSpot(LootKind.HiddenMechanism, "Bookshelf", SpotAt, yaw))), 0.25f, "how near it comes to its candle, metres");
        }

        // How near a thing comes to what stands on the floor at a place, metres: by the boxes of its parts, each in its own measure.
        private static float Near(Transform thing, Vector3 place)
        {
            float near = float.MaxValue;
            foreach (MeshFilter part in thing.GetComponentsInChildren<MeshFilter>())
            {
                if (part.sharedMesh == null || !part.GetComponent<Renderer>().enabled) continue;
                for (float up = 0.05f; up < 0.5f; up += 0.1f)
                {
                    Vector3 at = place + Vector3.up * up;
                    Vector3 nearest = part.transform.TransformPoint(part.sharedMesh.bounds.ClosestPoint(part.transform.InverseTransformPoint(at)));
                    near = Mathf.Min(near, Vector3.Distance(at, nearest));
                }
            }
            return near;
        }

        // The dark behind its doors is a black copy of the doors, and they have barred windows: the lit wall showed through both.
        [TestCase(false)]
        [TestCase(true)]
        public void TheVault_IsNotSeenThrough_ShutOrOpen(bool open)
        {
            Assume.That(_game.VaultDoorModel != null, "the game has the vault's door");
            Transform spot = Build(LootKind.RuneVault, "Warded vault", 90f), visual = spot.Find("Visual");
            if (open) spot.GetComponent<LootInteractable>().ShowOpened();
            foreach (Renderer r in visual.GetComponentsInChildren<Renderer>())
                if (ModelFit.IsSeeThrough(r.sharedMaterial)) r.enabled = false;   // the ward
            Bounds vault = ModelFit.ShownBounds(spot, visual.Find("Door").gameObject);
            List<MeshCollider> solid = Solid(visual);
            var eye = new Vector3(0f, EyeHeight, vault.max.z + EyeAway);
            int looks = 0, through = 0;
            for (float x = -0.7f; x <= 0.7f; x += 0.02f)
                for (float y = 0.1f; y <= 1.7f; y += 0.02f)
                {
                    Vector3 look = new Vector3(x, y, vault.min.z) - eye;   // to a place in the plane of the vault's back
                    looks++;
                    if (!Meets(solid, spot.TransformPoint(eye), spot.TransformDirection(look.normalized), look.magnitude + 0.2f).HasValue) through++;
                }
            Assert.AreEqual(0, through, $"of {looks} looks at its doors, how many go through to the wall behind");
        }

        // It was fitted by its length, and came out as high as a stool: 0.48 m.
        [Test]
        public void TheAlchemistsTable_IsAsHighAsATable_AndStandsClearOfItsWall()
        {
            Assume.That(_game.AlchemyTableModel != null, "the game has the table");
            Transform spot = Build(LootKind.AlchemistSeal, "Alchemist's seal", 0f);
            Bounds table = ModelFit.LocalBounds(spot, spot.Find("Visual/TableModel").gameObject);
            var blocks = spot.Find("Visual").GetComponentInChildren<BoxCollider>();

            Assert.That(table.max.y, Is.InRange(0.68f, 0.95f), "a table to stand at, metres");
            Assert.Greater(table.min.z, -SealWall, "its back is in the wall's timbers");
            Assert.Less(Vector3.Distance(blocks.bounds.size, table.size), 0.05f, "what blocks the way is the size of the table that is seen");
        }

        // When a raid begins its jars, its dish and its seal are put on the wood, which is uneven, with gaps between its boards.
        [TestCase(0f)]
        [TestCase(90f)]
        public void WhatStandsOnTheAlchemistsTable_StandsOnItsWood_AndNotOverItsEdge(float yaw)
        {
            Assume.That(_game.AlchemyTableModel != null && _game.SealDishModel != null, "the game has the table and what belongs on it");
            Transform spot = Build(LootKind.AlchemistSeal, "Alchemist's seal", yaw), visual = spot.Find("Visual");
            List<MeshCollider> wood = Solid(visual.Find("TableModel"));
            spot.GetComponent<LootInteractable>().Ready(_game);
            var seal = visual.GetComponent<SealRig>();
            Assert.IsNotNull(seal, "it is on it");
            Assert.IsFalse(visual.Find("Sigil").gameObject.activeSelf, "the map's own, plain seal is not seen any more");
            Assert.Greater(Vector3.Dot(seal.Frame.forward, -spot.forward), 0.99f, "it is turned to who stands before it");

            float Over(Vector3 at) => at.y - (2f - (Meets(wood, new Vector3(at.x, 2f, at.z), Vector3.down, 2f) ?? 9f));
            foreach (Transform thing in Enumerable.Range(0, SealRig.Jars).Select(seal.JarOf).Append(seal.Dish))
            {
                List<Vector3> points = Points(thing);
                (float gap, float sunk) = Seat(points, wood);
                Assert.Less(gap, 0.0015f, $"how far {thing.name} is above the wood, metres");
                Assert.Less(sunk, 0.001f, $"how far any of {thing.name} is in the wood, metres");
                foreach (Vector3 foot in points.Where(p => p.y < thing.position.y + 0.002f))
                    Assert.Less(Over(foot), 0.012f, $"{thing.name} stands on the wood with the whole of its foot, {seal.Frame.InverseTransformPoint(foot)}");
            }
            foreach (string sheet in new[] { "SealBurnt", "SealLines", "SealSign1", "SealSign2", "SealSign3" })
                foreach (Vector3 corner in seal.Frame.Find(sheet).GetComponent<MeshFilter>().sharedMesh.vertices)
                    Assert.That(Over(seal.Frame.Find(sheet).TransformPoint(corner * 0.97f)), Is.InRange(0.0003f, 0.012f), $"{sheet} lies on the wood, at {corner}");
        }

        // When a raid begins a glow is put into its sockets, and it can be taken in both hands from then on.
        [TestCase(0f)]
        [TestCase(90f)]
        [TestCase(205f)]
        public void TheRelicsGlow_IsRightBeforeTheMetalOfItsSockets_AndItStandsAsItStood(float yaw)
        {
            Assume.That(_game.RelicIdolModel != null, "the game has the relic");
            Transform spot = Build(LootKind.CursedRelic, "Cursed relic", yaw), skull = spot.Find("Visual/Relic");
            var stood = new Pose(skull.position, skull.rotation);
            spot.GetComponent<LootInteractable>().Ready(_game);
            var relic = spot.GetComponentInChildren<RelicRig>();
            Assert.IsNotNull(relic, "it is ready to be taken");
            Assert.Less(Vector3.Distance(stood.position, skull.position), 1e-5f, "it has not moved");
            Assert.Less(Quaternion.Angle(stood.rotation, skull.rotation), 0.01f, "nor turned");
            Assert.Greater(Vector3.Dot(relic.Frame.forward, -spot.forward), 0.99f, "it is turned to who stands before it");
            Assert.AreEqual(Points(skull).Min(p => p.y), relic.Frame.position.y, 0.002f, "its place is where it stands on the altar");

            List<MeshCollider> metal = Solid(skull);
            Transform[] sockets = relic.Held.GetComponentsInChildren<Transform>().Where(t => t.name == "Socket").ToArray();
            Assert.AreEqual(2, sockets.Length);
            foreach (Transform socket in sockets)
            {
                float? far = Meets(metal, socket.position - relic.Frame.forward * 0.2f, relic.Frame.forward, 0.5f);
                Assert.IsNotNull(far, "there is a socket behind it");
                Assert.That(far.Value - 0.2f, Is.InRange(0.001f, 0.035f), $"how far the glow is before its socket, metres, at {relic.Frame.InverseTransformPoint(socket.position)}");
            }
        }

        // The shrine was fitted by the width of its steps: the skulls on it were 0.10 m wide, a cat's.
        [Test]
        public void TheShrinesSkulls_AreLifeSize_AndItsTableStandsClearOfTheWall()
        {
            Assume.That(_game.ShrineTableModel != null, "the game has the shrine");
            Transform spot = Build(LootKind.RitualSkulls, "Ritual skulls", 0f);
            int skulls = 0;
            foreach (Renderer r in spot.GetComponentsInChildren<Renderer>())
            {
                if (r.name.IndexOf("skull", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                skulls++;
                float left = float.MaxValue, right = float.MinValue;   // of its points: the box round a turned part is wider than the part
                foreach (Vector3 point in Points(r.transform))
                {
                    left = Mathf.Min(left, point.x);
                    right = Mathf.Max(right, point.x);
                }
                Assert.That(right - left, Is.InRange(0.13f, 0.18f), r.name + "'s width, metres");
            }
            Assert.AreEqual(4, skulls);

            // The table is what stands on the steps: feel for its back half-way up it.
            Bounds all = ModelFit.LocalBounds(spot, spot.Find("Visual").gameObject);
            float? back = Meets(Solid(spot.Find("Visual/Model")), spot.TransformPoint(new Vector3(0f, all.max.y * 0.7f, all.min.z - 0.5f)), spot.forward, 4f);
            Assert.IsTrue(back.HasValue, "the table was found");
            Assert.Greater(all.min.z - 0.5f + back.Value, -SkullsWall, "the table's back is in the wall's timbers");
        }

        // A candle stands on the floor before every piece of loot. Beside a flame a thing burns out white, and one inside it is lost.
        [TestCase(LootKind.Safe, "Strongbox")]
        [TestCase(LootKind.TrappedChest, "Trapped coffer")]
        [TestCase(LootKind.HiddenMechanism, "Bookshelf")]
        [TestCase(LootKind.HiddenMechanism, "Loose stones")]
        [TestCase(LootKind.AlchemistSeal, "Alchemist's seal")]
        [TestCase(LootKind.RitualSkulls, "Ritual skulls")]
        [TestCase(LootKind.PuzzleBox, "Puzzle box")]
        [TestCase(LootKind.Winch, "Winch")]
        [TestCase(LootKind.RuneVault, "Warded vault")]
        [TestCase(LootKind.CursedRelic, "Cursed relic")]
        public void ItsCandle_StandsInFrontOfThePiece_NotInIt(LootKind kind, string name)
        {
            Transform spot = Build(kind, name, 90f);
            Vector3 candle = spot.InverseTransformPoint(ManorLighting.CandleSpot(new LootSpot(kind, name, SpotAt, 90f)));

            Assert.Greater(candle.z - ModelFit.ShownBounds(spot, spot.Find("Visual").gameObject).max.z, 0.12f, "how far the candle is in front of the piece, metres");
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void NoFurniture_StandsInAPieceOfLoot_OrOnItsCandle(bool undercity, bool opened)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<DecorCatalog>("Assets/Gravelight/Config/DecorCatalog.asset");
            Assume.That(catalog != null, "the decor catalogue is written by the map builder");
            var layout = Made(ScriptableObject.CreateInstance<ManorConfig>());
            if (undercity) UndercityLayout.Fill(layout);
            Transform decor = DecorBuilder.Build(Made(new GameObject("Root")).transform, layout.Decor, catalog);
            LootBuilder.Build(_parent, layout.LootSpots, _game, null, Vector3.zero, 4f, true);
            var problems = new List<string>();
            foreach (LootSpot loot in layout.LootSpots)
            {
                Transform spot = _parent.Find(loot.Name);
                if (spot == null) continue;   // a pocket to pick
                if (opened) spot.GetComponent<LootInteractable>().ShowOpened();
                Transform piece = spot.Find("Visual");
                Bounds taken = Shown(piece);
                Vector3 candle = ManorLighting.CandleSpot(loot);
                foreach (Transform thing in decor)
                {
                    if (thing.name == "carpet") continue;
                    Bounds b = Shown(thing);
                    if (b.min.y < 0.3f && Mathf.Abs(candle.x - b.center.x) < b.extents.x + 0.1f && Mathf.Abs(candle.z - b.center.z) < b.extents.z + 0.1f)
                        problems.Add($"{thing.name} at {thing.position} stands on the candle of '{loot.Name}'");
                    if (b.Intersects(taken) && InEachOther(piece.gameObject, thing.gameObject, b, taken))
                        problems.Add($"{thing.name} at {thing.position} is in '{loot.Name}'");
                }
            }
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        private static Bounds Shown(Transform thing)
        {
            var b = new Bounds();
            bool any = false;
            foreach (Renderer r in thing.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                if (any) b.Encapsulate(r.bounds);
                else b = r.bounds;
                any = true;
            }
            return b;
        }

        // Whether two things fill the same place: somewhere, from the lowest to the highest of one at that spot is some of the other.
        private static bool InEachOther(GameObject one, GameObject other, Bounds a, Bounds b)
        {
            const float Step = 0.03f, Deep = 0.01f;
            using (var first = new ModelSurface(one))
            using (var second = new ModelSurface(other))
                for (float x = Mathf.Max(a.min.x, b.min.x) + Step * 0.5f; x < Mathf.Min(a.max.x, b.max.x); x += Step)
                    for (float z = Mathf.Max(a.min.z, b.min.z) + Step * 0.5f; z < Mathf.Min(a.max.z, b.max.z); z += Step)
                        if (Column(first, x, z, out float low, out float high) && Column(second, x, z, out float from, out float to) && Mathf.Min(high, to) - Mathf.Max(low, from) > Deep)
                            return true;
            return false;
        }

        private static bool Column(ModelSurface surface, float x, float z, out float low, out float high)
        {
            low = high = 0f;
            if (!surface.Meets(new Vector3(x, -1f, z), Vector3.up, 6f, out RaycastHit under) || !surface.Meets(new Vector3(x, 5f, z), Vector3.down, 6f, out RaycastHit over)) return false;
            low = under.point.y;
            high = over.point.y;
            return true;
        }

        [Test]
        public void AClueNote_IsASheetOfParchmentOnTheFloor_NotABrick()
        {
            Build(LootKind.AlchemistSeal, "Alchemist's seal", 0f);
            Transform note = _parent.Find("ClueNote_Alchemist's seal");
            Assert.IsNotNull(note, "the seal has a note");
            Renderer[] parts = note.GetComponentsInChildren<Renderer>();
            Assert.IsNotEmpty(parts);
            foreach (Renderer r in parts) Assert.IsFalse(IsPlainShape(r), r.name + " is one of Unity's plain shapes");

            Bounds b = ModelFit.LocalBounds(_parent, note.gameObject);
            Assert.That(b.min.y, Is.InRange(-0.002f, 0.004f), "it lies on the floor");
            Assert.Less(b.size.y, 0.05f, "it lies flat, but for its curling ends");
            Assert.That(Mathf.Max(b.size.x, b.size.z), Is.InRange(0.25f, 0.4f), "the size of a sheet");
            Assert.IsNotNull(parts[0].sharedMaterial.GetTexture("_BaseColorMap"), "there is writing on it");
        }

        [Test]
        public void ASparksLight_IsHottestInItsMiddle_AndGoneByItsPicturesEdge()
        {
            Assert.AreEqual(1f, SigilAssets.Spark(0f, 0f), 1e-4f);
            for (float a = -1f; a <= 1f; a += 0.01f)
            {
                Assert.Less(SigilAssets.Spark(a, 1f), 0.002f, "the top edge would show as a line");
                Assert.Less(SigilAssets.Spark(1f, a), 0.002f, "the side edge would show as a line");
            }
            Assert.Greater(SigilAssets.Spark(0f, 0.4f), SigilAssets.Spark(0.15f, 0.4f) + 0.2f, "a ray stands out from what is beside it");
        }

        // The glass only took on a colour: in a dark corner an open exit's lanterns were black.
        [Test]
        public void AnExitsLantern_ShinesWhileTheExitIsOpen_AndIsDarkWhileItIsShut()
        {
            var glass = Made(GameObject.CreatePrimitive(PrimitiveType.Cube)).GetComponent<Renderer>();
            var exit = Made(new GameObject("Exit")).AddComponent<ExitPoint>();
            exit.Configure("Gate", new[] { glass }, new Color(0.35f, 0.85f, 0.5f), Color.grey, null);
            var block = new MaterialPropertyBlock();

            exit.SetOpen(true);
            glass.GetPropertyBlock(block);
            Assert.Greater(block.GetColor("_EmissiveColor").maxColorComponent, 0.5f, "an open exit's glass gives light of its own");

            exit.SetOpen(false);
            glass.GetPropertyBlock(block);
            Assert.AreEqual(0f, block.GetColor("_EmissiveColor").maxColorComponent, 1e-4f, "a shut one's gives none");
        }
    }
}
