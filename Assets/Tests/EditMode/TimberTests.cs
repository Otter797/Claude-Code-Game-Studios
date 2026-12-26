using System.Collections.Generic;
using System.Linq;
using Gravelight.Game;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The grain of a timber runs along it. The wood is laid on from the world's own axes, so half the beams had it across
    /// their undersides and looked like combs, and the sills and rails of the yard's front were cut from posts (model audit,
    /// 2026-12-25).
    /// </summary>
    public sealed class TimberTests
    {
        // The woods of the timbers, and whether their grain runs up a wall rather than along it.
        private static readonly Dictionary<string, bool> RunsUp = new Dictionary<string, bool>
        {
            ["Manor_CeilingTimber"] = false, ["Manor_CeilingTimberUp"] = true, ["Manor_FrameTimberLevel"] = false, ["Manor_FrameTimber"] = true,
        };

        // How far the grain of a brace may lie from its own line, degrees, and how far its picture may be stretched, a share.
        private const float Off = 5f, Stretch = 0.03f;

        // Which way the grain lies on a side that faces along a world axis: the picture's own up is laid along Y, Z and Y
        // on sides that face along X, Y and Z, and its right along Z, X and X (HDRP's triplanar mapping).
        private static Vector3 Grain(bool up, int facing) =>
            up ? facing == 1 ? Vector3.forward : Vector3.up : facing == 0 ? Vector3.forward : Vector3.right;

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object made in _made) Object.DestroyImmediate(made);
            _made.Clear();
        }

        private T Made<T>(T made) where T : Object
        {
            _made.Add(made);
            return made;
        }

        // Every way a timber can lie on the axes of the world, by the size of the block or by the turn of what it belongs to.
        [TestCase(3f, 0.2f, 0.1f, 0f, 0f)]
        [TestCase(0.2f, 0.1f, 3f, 0f, 0f)]
        [TestCase(0.1f, 3f, 0.2f, 0f, 0f)]
        [TestCase(3f, 0.2f, 0.1f, 90f, 0f)]
        [TestCase(0.2f, 0.1f, 3f, -90f, 0f)]
        [TestCase(3f, 0.2f, 0.1f, 180f, 0f)]
        [TestCase(3f, 0.2f, 0.1f, 0f, 60f)]    // a steep brace, where there is no wood for braces
        [TestCase(3f, 0.2f, 0.1f, 90f, 30f)]   // a shallow one, on a house turned a quarter
        public void ATimber_HasItsGrainAlongIt_WhicheverWayItLies(float x, float y, float z, float yaw, float slant)
        {
            Shader any = Shader.Find("Hidden/InternalErrorShader");
            Material level = Made(new Material(any)), up = Made(new Material(any));
            Transform house = Made(new GameObject("House")).transform;
            Transform block = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            block.SetParent(house, false);
            block.localScale = new Vector3(x, y, z);
            house.rotation = Quaternion.Euler(0f, yaw, 0f);
            block.localRotation = Quaternion.Euler(0f, 0f, slant);

            Timbers.Lay(block, new Timbers.Wood(level, up));

            var drawn = block.GetComponent<Renderer>();
            Vector3 along = x > y && x > z ? block.right : y > z ? block.up : block.forward;
            for (int facing = 0; facing < 3; facing++)
            {
                if (Mathf.Abs(along[facing]) > 0.1f) continue;   // its ends, and the slanted sides of a brace
                float lies = Vector3.Angle(Grain(BuiltBlocks.On(drawn, facing) == up, facing), along);
                Assert.LessOrEqual(Mathf.Min(lies, 180f - lies), 30.5f, $"degrees between the timber and the grain on its sides that face along {"xyz"[facing]}");
            }
            CollectionAssert.IsEmpty(Holes(block.GetComponent<MeshFilter>().sharedMesh), "it is still a whole block");
        }

        // A brace leans across the axes its wood would be laid on from: it has one of its own, laid along it by its own measure.
        [TestCase(3f, 0.16f, 0.09f, 0f, 58f)]
        [TestCase(3f, 0.16f, 0.09f, 90f, -58f)]
        [TestCase(2.74f, 0.16f, 0.09f, 180f, 30f)]
        [TestCase(0.16f, 2.7f, 0.09f, -90f, 20f)]
        public void ABrace_HasItsGrainAlongIt_OnEverySide(float x, float y, float z, float yaw, float slant)
        {
            Shader any = Shader.Find("Hidden/InternalErrorShader");
            Material measured = Made(new Material(any));
            var wood = new Timbers.Wood(Made(new Material(any)), Made(new Material(any)), measured);
            Transform house = Made(new GameObject("House")).transform;
            house.rotation = Quaternion.Euler(0f, yaw, 0f);
            Transform block = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            block.SetParent(house, false);
            block.localScale = new Vector3(x, y, z);
            Timbers.Lay(block, wood);
            block.localRotation = Quaternion.Euler(0f, 0f, slant);

            Timbers.Lay(block, wood);   // it was laid once before it was turned

            CollectionAssert.AreEqual(new[] { measured }, block.GetComponent<Renderer>().sharedMaterials);
            CollectionAssert.IsEmpty(Holes(block.GetComponent<MeshFilter>().sharedMesh), "it is still a whole block");
            CollectionAssert.IsEmpty(GrainOff(block.GetComponent<Renderer>()));
        }

        // Edges that do not have a triangle on either side, each seen from outside.
        private static List<string> Holes(Mesh mesh)
        {
            Vector3[] points = mesh.vertices;
            int[] corners = mesh.triangles;
            var open = new HashSet<(Vector3Int, Vector3Int)>();
            Vector3Int Place(int corner) => Vector3Int.RoundToInt(points[corners[corner]] * 100000f);
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3Int from = Place(i), to = Place(i % 3 == 2 ? i - 2 : i + 1);
                if (!open.Remove((to, from))) open.Add((from, to));
            }
            return open.Select(edge => $"{edge.Item1} to {edge.Item2}").ToList();
        }

        // What is wrong with the grain on the long sides of a brace whose picture lies by its UVs, in metres and with the grain along V.
        private static List<string> GrainOff(Renderer brace)
        {
            Transform block = brace.transform;
            Vector3 size = block.lossyScale;
            int length = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            Vector3 along = length == 0 ? block.right : length == 1 ? block.up : block.forward;
            Mesh mesh = block.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] at = mesh.vertices, normals = mesh.normals;
            Vector2[] uv = mesh.uv;
            int[] corners = mesh.triangles;
            var wrong = new List<string>();
            for (int i = 0; i < corners.Length; i += 3)
            {
                int a = corners[i], b = corners[i + 1], c = corners[i + 2];
                if (Mathf.Abs(normals[a][length]) > 0.5f) continue;   // its ends
                Vector3 one = block.TransformPoint(at[b]) - block.TransformPoint(at[a]), two = block.TransformPoint(at[c]) - block.TransformPoint(at[a]);
                Vector2 first = uv[b] - uv[a], second = uv[c] - uv[a];
                float area = first.x * second.y - second.x * first.y;
                Vector3 grain = (two * first.x - one * second.x) / area, across = (one * second.y - two * first.y) / area;
                float lies = Vector3.Angle(grain, along);
                if (Mathf.Min(lies, 180f - lies) > Off || Mathf.Abs(grain.magnitude - 1f) > Stretch || Mathf.Abs(across.magnitude - 1f) > Stretch)
                    wrong.Add($"{brace.name} at {brace.bounds.center}: the grain lies {lies:0} degrees off, {grain.magnitude:0.00} m of it to a metre of picture, {across.magnitude:0.00} across");
            }
            return wrong;
        }

        [Test]
        public void TheGrain_RunsAlongEveryBraceOfTheCity()
        {
            var built = new BuiltBlocks("AshfordManorGreybox", "ManorConfig");
            try
            {
                int looked = 0;
                var wrong = new List<string>();
                foreach (Renderer timber in built.All)
                {
                    string wood = BuiltBlocks.On(timber, 0).name;
                    if (!RunsUp.ContainsKey(wood) && wood != "Manor_BraceTimber") continue;
                    Vector3 size = timber.transform.lossyScale;
                    Vector3 along = size.x >= size.y && size.x >= size.z ? timber.transform.right : size.y >= size.z ? timber.transform.up : timber.transform.forward;
                    if (Mathf.Max(Mathf.Abs(along.x), Mathf.Abs(along.y), Mathf.Abs(along.z)) > 0.99f) continue;   // it stands straight
                    looked++;
                    if (wood != "Manor_BraceTimber") wrong.Add($"{timber.name} at {timber.bounds.center} wears {wood}, which lies along the axes of the world");
                    else wrong.AddRange(GrainOff(timber));
                }
                Assert.Greater(looked, 40, "braces looked at");
                Assert.IsEmpty(wrong, $"{wrong.Count} faults on {looked} braces:\n" + string.Join("\n", wrong));
            }
            finally
            {
                built.Close();
            }
        }

        [Test]
        public void AWoodPaintedOneWay_ServesForBoth()
        {
            Material only = Made(new Material(Shader.Find("Hidden/InternalErrorShader")));
            Transform block = Made(GameObject.CreatePrimitive(PrimitiveType.Cube)).transform;
            block.localScale = new Vector3(0.2f, 0.1f, 3f);
            Timbers.Lay(block, new Timbers.Wood(null, only));
            CollectionAssert.AreEqual(new[] { only }, block.GetComponent<Renderer>().sharedMaterials);
        }

        [Test]
        public void TheGrain_RunsAlongEveryTimberOfTheManor()
        {
            var built = new BuiltBlocks("AshfordManorGreybox", "ManorConfig");
            try
            {
                int looked = 0;
                var wrong = new List<string>();
                foreach (Renderer timber in built.All)
                {
                    if (!RunsUp.ContainsKey(BuiltBlocks.On(timber, 0).name)) continue;
                    Vector3 size = timber.transform.lossyScale;
                    float longest = Mathf.Max(size.x, size.y, size.z), next = size.x + size.y + size.z - longest - Mathf.Min(size.x, size.y, size.z);
                    if (longest < next * 1.5f) continue;   // too stout to have a length
                    looked++;
                    Vector3 along = longest == size.x ? timber.transform.right : longest == size.y ? timber.transform.up : timber.transform.forward;
                    for (int facing = 0; facing < 3; facing++)
                    {
                        if (Mathf.Abs(along[facing]) > 0.9f) continue;   // its ends
                        if (Mathf.Abs(along[facing]) > 0.1f && Mathf.Abs(along[facing]) < 0.9f) continue;   // a brace: these are its slanted sides
                        float lies = Vector3.Angle(Grain(RunsUp[BuiltBlocks.On(timber, facing).name], facing), along);
                        if (Mathf.Min(lies, 180f - lies) > 45.5f) wrong.Add($"{timber.name} at {timber.bounds.center}, its sides that face along {"xyz"[facing]}");
                    }
                }
                Assert.Greater(looked, 400, "timbers looked at");
                Assert.IsEmpty(wrong, $"{wrong.Count} sides with the grain across them, on {looked} timbers:\n" + string.Join("\n", wrong));
            }
            finally
            {
                built.Close();
            }
        }
    }
}
