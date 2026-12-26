using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Game;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The timber frames of the city's houses leave room for what is in them. Their posts stood right before windows, and their braces
    /// ran across windows and doors; the shutters hung a hand's breadth from their window, half behind the posts. From across the
    /// street nobody saw it, from the lane behind the Servants' Gate it is four metres away (2026-12-26).
    /// </summary>
    public sealed class TownhouseTests
    {
        private const int Rows = 12;            // so many rows of houses are looked at, each other houses
        private const float RowLength = 40f;
        private const float Before = 0.06f;     // this far before the wall there are posts and braces, but no glass and no door, metres
        private const float Mullion = 0.04f;    // the bar in the middle of a window is meant to be there: half its width and a little, metres
        private const float Frame = 0.1f;       // the width of the timbers round a window, metres

        private GameObject _root;
        private CityConfig _city;
        private Material _stuff;
        private List<Transform> _houses;

        [OneTimeSetUp]
        public void Build()
        {
            _root = new GameObject("Townhouses");
            _city = ScriptableObject.CreateInstance<CityConfig>();
            _stuff = new Material(Shader.Find("HDRP/Lit"));
            var m = new ArenaMaterials { LimePlaster = _stuff, Planks = _stuff, WindowLit = _stuff, WindowDark = _stuff, Slate = _stuff };
            for (int seed = 0; seed < Rows; seed++)
                CityBuilder.Houses(_root.transform, m, _city, null, seed, Vector3.forward * seed * 20f, Vector3.back, Vector3.right, 0f, RowLength, 8f, near: true);
            _houses = _root.GetComponentsInChildren<Transform>().Where(t => t.name == "House").ToList();
        }

        [OneTimeTearDown]
        public void Clear()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_city);
            Object.DestroyImmediate(_stuff);
        }

        [Test]
        public void NoPostAndNoBrace_RunsAcross_AWindowOrADoor()
        {
            int openings = 0;
            var wrong = new List<string>();
            foreach (Transform house in _houses)
            {
                Transform[] timbers = Named(house, "Post", "Brace");
                foreach (Transform o in Named(house, "Glass", "Door"))
                {
                    openings++;
                    foreach (Vector2 p in Over(o))
                    {
                        if (o.name == "Glass" && Mathf.Abs(p.x - o.localPosition.x) < Mullion) continue;
                        Transform across = timbers.FirstOrDefault(t => Holds(t, new Vector3(p.x, p.y, o.localPosition.z + (o.name == "Glass" ? 0.02f : 0.04f) - Before)));
                        if (across == null) continue;
                        wrong.Add($"a {across.name} across the {o.name} at {house.TransformPoint(o.localPosition)}");
                        break;
                    }
                }
            }
            Assert.Greater(openings, 200, "windows and doors looked at");
            Assert.IsEmpty(wrong, $"{wrong.Count} of {openings}:\n" + string.Join("\n", wrong.Take(20)));
        }

        [Test]
        public void Shutters_HangFromTheirWindow_AndNothingStandsBeforeThem()
        {
            int shutters = 0;
            var wrong = new List<string>();
            foreach (Transform house in _houses)
            {
                Transform[] timbers = Named(house, "Post", "Brace", "Rail"), windows = Named(house, "Glass");
                foreach (Transform s in house.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Shutter")))
                {
                    shutters++;
                    float gap = windows.Where(w => Mathf.Abs(w.localPosition.y - s.localPosition.y) < 0.1f)
                        .Min(w => Mathf.Abs(w.localPosition.x - s.localPosition.x) - (w.localScale.x + s.localScale.x) * 0.5f - Frame);
                    if (gap > 0.01f) wrong.Add($"{gap * 100f:0} cm between the shutter at {house.TransformPoint(s.localPosition)} and its window");
                    float face = s.localPosition.z - s.localScale.z * 0.5f - 0.002f;
                    if (Over(s).Any(p => timbers.Any(t => Holds(t, new Vector3(p.x, p.y, face))))) wrong.Add($"a timber before the shutter at {house.TransformPoint(s.localPosition)}");
                }
            }
            Assert.Greater(shutters, 50, "shutters looked at");
            Assert.IsEmpty(wrong, $"{wrong.Count} at {shutters} shutters:\n" + string.Join("\n", wrong.Take(20)));
        }

        [Test]
        public void TheFrames_AreStillFrames()
        {
            int braced = _houses.Count(h => Named(h, "Brace").Length > 0);
            Assert.Greater(_houses.Count, 50, "houses");
            Assert.Greater(_houses.Average(h => Named(h, "Post").Length), 8.0, "posts on a house");
            Assert.Greater(braced, _houses.Count * 0.9f, "houses with braces");
        }

        private static Transform[] Named(Transform house, params string[] names) => house.GetComponentsInChildren<Transform>().Where(t => names.Contains(t.name)).ToArray();

        // Places spread over the front of a block, in its house's own measure.
        private static IEnumerable<Vector2> Over(Transform block)
        {
            for (int x = 0; x <= 8; x++)
                for (int y = 0; y <= 10; y++)
                    yield return new Vector2(block.localPosition.x + (x / 8f - 0.5f) * block.localScale.x * 0.96f, block.localPosition.y + (y / 10f - 0.5f) * block.localScale.y * 0.96f);
        }

        private static bool Holds(Transform block, Vector3 at)
        {
            Vector3 p = Quaternion.Inverse(block.localRotation) * (at - block.localPosition);
            return Mathf.Abs(p.x) < block.localScale.x * 0.5f && Mathf.Abs(p.y) < block.localScale.y * 0.5f && Mathf.Abs(p.z) < block.localScale.z * 0.5f;
        }
    }
}
