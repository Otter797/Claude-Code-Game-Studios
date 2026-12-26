using Gravelight.Config;
using Gravelight.Game;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>How the decor builder sizes and turns the pieces it stands in rooms.</summary>
    public class DecorBuilderTests
    {
        private const float Tolerance = 0.001f;

        [Test]
        public void APieceTurnedOnItsSpot_IsTheSameSizeAsOneSetStraight()
        {
            // A table 2 m long, 1 m deep, fitted to 2 m along its longest side, set straight and at 45 degrees.
            GameObject table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.transform.localScale = new Vector3(2f, 0.8f, 1f);
            var catalog = ScriptableObject.CreateInstance<DecorCatalog>();
            catalog.Entries = new[] { new DecorEntry { Id = "table", Model = table, Measure = ModelFit.Measure.LongestHorizontal, Size = 2f } };
            var root = new GameObject("Root").transform;
            try
            {
                Transform decor = DecorBuilder.Build(root, new[] { new DecorSpot("table", 0f, 0f, 0f), new DecorSpot("table", 5f, 0f, 45f) }, catalog);
                Transform straight = decor.GetChild(0), turned = decor.GetChild(1);
                Assert.AreEqual(straight.GetChild(0).localScale.x, turned.GetChild(0).localScale.x, Tolerance,
                    "at 45 degrees it was measured wider and shrunk");
                Assert.AreEqual(45f, turned.localEulerAngles.y, 0.01f, "the piece keeps its spot's turn");
            }
            finally
            {
                Object.DestroyImmediate(root.gameObject);
                Object.DestroyImmediate(table);
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void APieceWithScannedGround_IsSetIntoTheFloorByItsSink_AndOthersStandOnIt()
        {
            // A heap half a metre tall whose lowest fifth is the ground it was scanned with, and a plain crate.
            GameObject heap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            heap.transform.localScale = new Vector3(2f, 0.5f, 2f);
            GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var catalog = ScriptableObject.CreateInstance<DecorCatalog>();
            catalog.Entries = new[]
            {
                new DecorEntry { Id = "heap", Model = heap, Measure = ModelFit.Measure.LongestHorizontal, Size = 1f, Sink = 0.2f },
                new DecorEntry { Id = "crate", Model = crate, Measure = ModelFit.Measure.Height, Size = 0.6f },
            };
            var root = new GameObject("Root").transform;
            try
            {
                Transform decor = DecorBuilder.Build(root, new[] { new DecorSpot("heap", 0f, 0f, 30f), new DecorSpot("crate", 5f, 0f, 0f) }, catalog);
                Bounds sunk = decor.GetChild(0).GetComponentInChildren<Renderer>().bounds;
                Bounds stood = decor.GetChild(1).GetComponentInChildren<Renderer>().bounds;
                Assert.AreEqual(0.25f, sunk.size.y, Tolerance, "fitted to a metre across, the heap is a quarter of a metre tall");
                Assert.AreEqual(-0.05f, sunk.min.y, Tolerance, "its lowest fifth lies under the floor");
                Assert.AreEqual(0.2f, sunk.max.y, Tolerance, "and the rest shows above it");
                Assert.AreEqual(0f, stood.min.y, Tolerance, "a piece with no sink stands on the floor");
            }
            finally
            {
                Object.DestroyImmediate(root.gameObject);
                Object.DestroyImmediate(heap);
                Object.DestroyImmediate(crate);
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void APieceForAWall_StandsAgainstIt_UnlessItHasFlames()
        {
            // A wall 2 m behind four spots, with piers half a metre deep on both sides of the last, and a wall 1.5 m to the left of a fifth.
            const float far = 40f, air = 0.03f;
            var walls = new GameObject("Walls");
            walls.transform.position = new Vector3(far, 0f, far);
            Block(walls.transform, new Vector3(5f, 1.5f, -2.25f), new Vector3(30f, 3f, 0.5f));
            Block(walls.transform, new Vector3(15.9f, 1.5f, -1.75f), new Vector3(0.4f, 3f, 0.5f));
            Block(walls.transform, new Vector3(14.1f, 1.5f, -1.75f), new Vector3(0.4f, 3f, 0.5f));
            Block(walls.transform, new Vector3(-1.75f, 1.5f, 20f), new Vector3(0.5f, 3f, 10f));
            GameObject rack = GameObject.CreatePrimitive(PrimitiveType.Cube), stand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rack.transform.localScale = new Vector3(2f, 1f, 0.4f);
            var catalog = ScriptableObject.CreateInstance<DecorCatalog>();
            catalog.Entries = new[]
            {
                new DecorEntry { Id = "rack", Model = rack, Measure = ModelFit.Measure.Width, Size = 2f, Solid = true },
                new DecorEntry { Id = "stand", Model = stand, Measure = ModelFit.Measure.Height, Size = 0.4f, Fire = new DecorFire { Lumens = 30f, Range = 2f, Color = Color.white } },
            };
            var root = new GameObject("Root").transform;
            root.position = walls.transform.position;
            try
            {
                Transform decor = DecorBuilder.Build(root, new[]
                {
                    new DecorSpot("rack", Vector3.zero, 0f, againstWall: true), new DecorSpot("rack", Vector3.right * 5f, 0f), new DecorSpot("stand", Vector3.right * 10f, 0f, againstWall: true),
                    new DecorSpot("rack", Vector3.right * 15f, 0f, againstWall: true), new DecorSpot("rack", Vector3.forward * 20f, 90f, againstWall: true),
                }, catalog);

                Assert.AreEqual(-2f + air + 0.2f, decor.GetChild(0).localPosition.z, 0.005f, "its back is at the wall");
                Assert.AreEqual(0f, decor.GetChild(1).localPosition.z, Tolerance, "one that is not for a wall stays");
                Assert.AreEqual(0f, decor.GetChild(2).localPosition.z, Tolerance, "a fire keeps off it");
                Assert.AreEqual(-1.5f + air + 0.2f, decor.GetChild(3).localPosition.z, 0.005f, "the piers beside it stop it");
                Assert.AreEqual(-1.5f + air + 0.2f, decor.GetChild(4).localPosition.x, 0.005f, "a turned one goes the way its back is");
                Assert.IsTrue(decor.GetChild(0).GetComponent<BoxCollider>().enabled, "and it still blocks the way");
            }
            finally
            {
                foreach (Object o in new Object[] { root.gameObject, walls, rack, stand, catalog }) Object.DestroyImmediate(o);
            }
        }

        // Something solid to stand against.
        private static void Block(Transform parent, Vector3 at, Vector3 size)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.transform.SetParent(parent, false);
            block.transform.localPosition = at;
            block.transform.localScale = size;
        }

        [Test]
        public void AThingSetOnABench_LiesOnItsTop_NotAsHighAsItsBack()
        {
            // A bench whose top is at 0.9 m, with a board standing behind it up to 1.9 m.
            var bench = new GameObject("Bench");
            Box(bench.transform, new Vector3(0f, 0.45f, 0f), new Vector3(2f, 0.9f, 1f));
            Box(bench.transform, new Vector3(0f, 1.4f, -0.45f), new Vector3(2f, 1f, 0.1f));
            GameObject jug = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var catalog = ScriptableObject.CreateInstance<DecorCatalog>();
            catalog.Entries = new[]
            {
                new DecorEntry { Id = "bench", Model = bench, Measure = ModelFit.Measure.Height, Size = 1.9f, Solid = true },
                new DecorEntry { Id = "jug", Model = jug, Measure = ModelFit.Measure.Height, Size = 0.2f },
            };
            var root = new GameObject("Root").transform;
            try
            {
                Transform decor = DecorBuilder.Build(root, new[] { new DecorSpot("bench", 3f, 4f, 0f), new DecorSpot("jug", 3.2f, 4.1f, 0f, 0f, true) }, catalog);
                Transform built = decor.Find("bench");

                Assert.AreEqual(0.9f, decor.Find("jug").position.y, 0.01f, "the jug's foot");
                Assert.IsTrue(built.GetComponent<BoxCollider>().enabled, "the bench still blocks the way");
                Assert.IsEmpty(built.GetComponentsInChildren<MeshCollider>(true), "nothing used to find its top is left on it");
            }
            finally
            {
                Object.DestroyImmediate(root.gameObject);
                Object.DestroyImmediate(bench);
                Object.DestroyImmediate(jug);
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void AThingSetOnASlopingTop_LiesAlongIt()
        {
            // A desk's lid that rises 10 degrees away from the sitter.
            const float slope = 10f;
            var desk = new GameObject("Desk");
            Box(desk.transform, new Vector3(0f, 0.7f, 0f), new Vector3(2f, 0.1f, 1f));
            desk.transform.GetChild(0).localRotation = Quaternion.Euler(-slope, 0f, 0f);
            GameObject book = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var catalog = ScriptableObject.CreateInstance<DecorCatalog>();
            catalog.Entries = new[]
            {
                new DecorEntry { Id = "desk", Model = desk, Measure = ModelFit.Measure.LongestHorizontal, Size = 2f, Solid = true },
                new DecorEntry { Id = "book", Model = book, Measure = ModelFit.Measure.Height, Size = 0.1f },
            };
            var root = new GameObject("Root").transform;
            try
            {
                Transform decor = DecorBuilder.Build(root, new[] { new DecorSpot("desk", 0f, 0f, 0f), new DecorSpot("book", 0.3f, 0f, 90f, 0f, true) }, catalog);
                Transform lid = decor.Find("desk").GetComponentInChildren<MeshFilter>().transform, set = decor.Find("book");

                Assert.AreEqual(0f, Vector3.Angle(lid.up, set.up), 0.1f, "the book lies flat on the lid");
                Assert.AreEqual(90f, Vector3.Angle(Vector3.forward, set.forward), slope + 0.1f, "and is still turned as its spot says");
            }
            finally
            {
                Object.DestroyImmediate(root.gameObject);
                Object.DestroyImmediate(desk);
                Object.DestroyImmediate(book);
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void APieceWithFlames_LightsItsRoomInFull_AndItselfFaintly()
        {
            GameObject stand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var catalog = ScriptableObject.CreateInstance<DecorCatalog>();
            catalog.Entries = new[]
            {
                new DecorEntry
                {
                    Id = "stand", Model = stand, Measure = ModelFit.Measure.Height, Size = 2f,
                    Fire = new DecorFire { At = new Vector3(0.5f, 1f, 0.5f), Lumens = 400f, Range = 5f, OwnLumens = 20f, Color = Color.red },
                },
                new DecorEntry { Id = "stool", Model = stand, Measure = ModelFit.Measure.Height, Size = 1f },
            };
            var root = new GameObject("Root").transform;
            try
            {
                Transform decor = DecorBuilder.Build(root, new[] { new DecorSpot("stand", 3f, 4f, 0f), new DecorSpot("stool", 5f, 4f, 0f) }, catalog);
                Transform lit = decor.Find("stand");
                Light[] lights = lit.GetComponentsInChildren<Light>();
                Assert.AreEqual(2, lights.Length);
                Light room = System.Array.Find(lights, l => l.name == "Light"), own = System.Array.Find(lights, l => l.name == "HolderGlow");
                uint piece = lit.GetComponentInChildren<Renderer>().renderingLayerMask, other = decor.Find("stool").GetComponentInChildren<Renderer>().renderingLayerMask;

                Assert.AreEqual(400f / (4f * Mathf.PI), room.intensity, 0.01f, "candela: a point light spreads its lumens over a whole sphere");
                Assert.AreEqual(20f / (4f * Mathf.PI), own.intensity, 0.01f);
                Assert.AreEqual(new Vector3(3f, 2f, 4f), room.transform.position, "at the stand's top");
                Assert.AreEqual(0u, piece & LayersOf(room), "the room's light, so close, would draw the stand plain white");
                Assert.AreNotEqual(0u, other & LayersOf(room), "but it reaches what stands beside it");
                Assert.AreNotEqual(0u, piece & LayersOf(own));
                Assert.AreEqual(0u, other & LayersOf(own));
                Assert.IsEmpty(decor.Find("stool").GetComponentsInChildren<Light>(), "a piece with no flames has no light");
            }
            finally
            {
                Object.DestroyImmediate(root.gameObject);
                Object.DestroyImmediate(stand);
                Object.DestroyImmediate(catalog);
            }
        }

        private static uint LayersOf(Light light) => (uint)light.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>().lightlayersMask;

        private static void Box(Transform parent, Vector3 at, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetParent(parent, false);
            box.transform.localPosition = at;
            box.transform.localScale = size;
        }

        [Test]
        public void Sink_DoesNothing_WithoutAShareOrAModel()
        {
            var holder = new GameObject("Holder").transform;
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                box.transform.SetParent(holder, false);
                Assert.AreEqual(0f, ModelFit.Sink(box, 0f));
                Assert.AreEqual(0f, ModelFit.Sink(null, 0.5f));
                Assert.AreEqual(Vector3.zero, box.transform.localPosition);
                Assert.AreEqual(0.25f, ModelFit.Sink(box, 0.25f), Tolerance, "a quarter of a one-metre box");
                Assert.AreEqual(-0.25f, box.transform.localPosition.y, Tolerance);
            }
            finally
            {
                Object.DestroyImmediate(holder.gameObject);
            }
        }

        // A picture: a frame, and a pane with glass over a canvas.
        private static GameObject Picture(out Material wood, out Material glass, out Material canvas, out Material[] made)
        {
            GameObject picture = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Shader shader = picture.GetComponent<Renderer>().sharedMaterial.shader;
            wood = new Material(shader) { name = "picture_frame_wood" };
            glass = new Material(shader) { name = "picture_frame_Glass" };
            canvas = new Material(shader) { name = "picture_frame_artwork" };
            picture.GetComponent<Renderer>().sharedMaterial = wood;
            GameObject pane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            pane.name = "Pane";
            pane.transform.SetParent(picture.transform, false);
            pane.GetComponent<Renderer>().sharedMaterials = new[] { glass, canvas };
            made = new[] { wood, glass, canvas };
            return picture;
        }

        [Test]
        public void Swap_ReplacesTheMaterialsItNames_WhateverTheirCase_AndNoOthers()
        {
            GameObject picture = Picture(out Material wood, out _, out _, out Material[] made);
            var clear = new Material(wood) { name = "Clear" };
            var painting = new Material(wood) { name = "Painting" };
            try
            {
                int replaced = ModelFit.Swap(picture, new[]
                {
                    new MaterialSwap { Named = "_glass", With = clear },
                    new MaterialSwap { Named = "ARTWORK", With = painting },
                    new MaterialSwap { Named = "_wood", With = null },   // nothing to put in its place: left alone
                });
                Assert.AreEqual(2, replaced);
                Assert.AreSame(wood, picture.GetComponent<Renderer>().sharedMaterial, "the frame keeps its wood");
                Material[] pane = picture.transform.Find("Pane").GetComponent<Renderer>().sharedMaterials;
                Assert.AreSame(clear, pane[0], "the glass is the clear one");
                Assert.AreSame(painting, pane[1], "the canvas is the painting");
                Assert.AreEqual(0, ModelFit.Swap(picture, null));
                Assert.AreEqual(0, ModelFit.Swap(picture, new[] { new MaterialSwap { Named = "brass", With = clear } }), "no material is called that");
            }
            finally
            {
                Object.DestroyImmediate(picture);
                foreach (Material m in made) Object.DestroyImmediate(m);
                Object.DestroyImmediate(clear);
                Object.DestroyImmediate(painting);
            }
        }

        [Test]
        public void APlacedPiece_GetsItsEntrysSwaps_AndTheModelItCameFromDoesNot()
        {
            GameObject picture = Picture(out _, out Material glass, out _, out Material[] made);
            var clear = new Material(glass) { name = "Clear" };
            var catalog = ScriptableObject.CreateInstance<DecorCatalog>();
            catalog.Entries = new[]
            {
                new DecorEntry
                {
                    Id = "frame", Model = picture, Measure = ModelFit.Measure.Height, Size = 1f,
                    Swaps = new[] { new MaterialSwap { Named = "_glass", With = clear } },
                },
            };
            var root = new GameObject("Root").transform;
            try
            {
                Transform decor = DecorBuilder.Build(root, new[] { new DecorSpot("frame", 0f, 0f, 0f, 1.5f) }, catalog);
                Renderer placed = null;
                foreach (Renderer r in decor.GetComponentsInChildren<Renderer>())
                    if (r.name == "Pane") placed = r;
                Assert.IsNotNull(placed);
                Assert.AreSame(clear, placed.sharedMaterials[0], "the placed picture has clear glass");
                Assert.AreSame(glass, picture.transform.Find("Pane").GetComponent<Renderer>().sharedMaterials[0], "the model keeps its own");
            }
            finally
            {
                Object.DestroyImmediate(root.gameObject);
                Object.DestroyImmediate(picture);
                Object.DestroyImmediate(catalog);
                foreach (Material m in made) Object.DestroyImmediate(m);
                Object.DestroyImmediate(clear);
            }
        }
    }
}
