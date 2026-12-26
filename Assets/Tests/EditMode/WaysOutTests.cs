using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravelight.Config;
using Gravelight.Game;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// What one sees through the gates. All four of the Undercity opened on nothing: the dark the map hangs in, and through one
    /// of them the lit vaults of other rooms far off in it. The manor's four looked out on bare hills in the photographed sky,
    /// with black ground before them (2026-12-26). These are the maps as they are built.
    /// </summary>
    public sealed class WaysOutTests
    {
        // A map, and the layout it is built from.
        private sealed class Built
        {
            public string Map, Layout;
            // The hole in the wall behind a gate: half its width, its height, and how far behind the gate it ends, metres.
            public float Half, High, Ends;
            // How far one looks, how far from a gate its rooms still matter, and how near to it what lies behind it may come, metres.
            public float Far, Near, From;
            // Under the open sky one sees that, if one looks up so steeply (the tangent). Lower than that the city has to stand.
            public float Sky = float.PositiveInfinity;
            // Where one can stand, seen from the gate: to the right of it, up, and into the room. The first few are as near as one gets.
            public Vector3[] Eyes;
        }

        private static readonly Dictionary<string, Built> Maps = new Dictionary<string, Built>
        {
            ["Undercity"] = new Built
            {
                Map = "UndercityGreybox", Layout = "UndercityLayout", Half = 2f, High = 4f, Ends = 1f, Far = 20f, Near = 20f, From = 0.5f,
                Eyes = new[]
                {
                    new Vector3(0f, 1.65f, -0.38f), new Vector3(1.2f, 1.65f, -0.38f), new Vector3(-1.2f, 1.65f, -0.38f), new Vector3(0f, 0.9f, -0.38f),
                    new Vector3(0f, 1.65f, 1f), new Vector3(0f, 1.65f, 3.5f), new Vector3(2.6f, 1.65f, 2.5f), new Vector3(-2.6f, 1.65f, 2.5f), new Vector3(0.9f, 1.65f, 6f), new Vector3(-1.4f, 0.9f, 8f),
                },
            },
            ["Manor"] = new Built
            {
                Map = "AshfordManorGreybox", Layout = "ManorConfig", Half = 1.1f, High = 2.5f, Ends = 0.25f, Far = 140f, Near = 12f, From = 0.15f, Sky = Mathf.Tan(7.5f * Mathf.Deg2Rad),
                Eyes = new[]
                {
                    new Vector3(0f, 1.65f, -0.04f), new Vector3(0.72f, 1.65f, -0.04f), new Vector3(-0.72f, 1.65f, -0.04f), new Vector3(0f, 0.9f, -0.04f),
                    new Vector3(0f, 1.65f, 0.8f), new Vector3(0f, 1.65f, 2.5f), new Vector3(1.5f, 1.65f, 1.6f), new Vector3(-1.5f, 1.65f, 1.6f), new Vector3(0.4f, 1.65f, 4f), new Vector3(-0.6f, 0.9f, 6f),
                },
            },
        };

        // How near together the places looked at are, metres.
        private const float Grid = 0.125f;
        private const string FarCity = "Assets/Gravelight/Textures/City_Skyline.png";

        private Built _map;
        private ManorConfig _layout;
        private Scene _scene;
        private Transform _root, _behind;
        private Texture2D _farCity;
        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly HashSet<Transform> _furniture = new HashSet<Transform>();

        private void Open(string name)
        {
            _map = Maps[name];
            _layout = AssetDatabase.LoadAssetAtPath<ManorConfig>($"Assets/Gravelight/Config/{_map.Layout}.asset");
            _scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{_map.Map}.unity", OpenSceneMode.Additive);
            _root = _scene.GetRootGameObjects().Select(g => g.transform).First(t => t.Find("Structure") != null);
            _behind = _root.Find(WaysOut.Group);
        }

        [TearDown]
        public void Close()
        {
            _made.ForEach(Object.DestroyImmediate);
            _made.Clear();
            _furniture.Clear();
            if (_farCity != null) Object.DestroyImmediate(_farCity);
            if (_scene.IsValid()) EditorSceneManager.CloseScene(_scene, true);
        }

        [TestCase("Undercity")]
        [TestCase("Manor")]
        public void ThroughEveryGate_OneSeesAWayOut_AndNotTheVoid(string map)
        {
            Open(map);
            ExitPoint[] gates = _root.GetComponentsInChildren<ExitPoint>();
            Assert.AreEqual(4, gates.Length, "gates on the map");
            See(gates);
            var wrong = new List<string>();
            int places = Mathf.RoundToInt(_map.Half * 2f / Grid) * Mathf.RoundToInt(_map.High / Grid) * _map.Eyes.Length;
            foreach (ExitPoint gate in gates)
            {
                int looked = 0, nothing = 0;
                var where = new List<string>();
                foreach (Vector3 stands in _map.Eyes)
                {
                    Vector3 eye = gate.transform.TransformPoint(stands);
                    for (float x = Grid * 0.5f - _map.Half; x < _map.Half; x += Grid)
                        for (float y = Grid * 0.5f; y < _map.High; y += Grid)
                        {
                            Vector3 way = gate.transform.TransformPoint(new Vector3(x, y, -_map.Ends)) - eye;
                            bool met = Physics.Raycast(eye, way, out RaycastHit hit, _map.Far, ~0, QueryTriggerInteraction.Ignore);
                            if (met && gate.transform.InverseTransformPoint(hit.point).z > 0.02f - _map.Ends) continue;   // a pier, or the gate itself
                            looked++;
                            if (way.y > _map.Sky * new Vector2(way.x, way.z).magnitude) continue;
                            if (met && (hit.transform.name.StartsWith(WaysOut.Group) ? Shows(hit) : Stands(hit, gate) || IsTheHouse(hit))) continue;
                            nothing++;
                            if (where.Count < 6) where.Add($"from {stands}, through the hole at {x:0.000}, {y:0.000}: {(met ? hit.transform.name : "nothing")}");
                        }
                }
                Assert.Greater(looked, places / 5, $"places looked at through {gate.DisplayName}");
                if (nothing > 0) wrong.Add($"{gate.DisplayName}: {nothing} of {looked} looks end in the void\n  {string.Join("\n  ", where)}");
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        [TestCase("Undercity")]
        [TestCase("Manor")]
        public void WhatLiesBehindAGate_StopsNobody_AndStaysBehindIt(string map)
        {
            Open(map);
            Assert.IsNotNull(_behind, "there is something behind the gates");
            Assert.IsEmpty(_behind.GetComponentsInChildren<Collider>(true), "the gate's own blocker is what stops one");
            ExitPoint[] gates = _root.GetComponentsInChildren<ExitPoint>();
            Assert.AreEqual(_layout.Exits.Length, gates.Length, "gates on the map");
            foreach (ExitPoint gate in gates)
            {
                Transform way = _behind.Find(gate.DisplayName);
                Assert.IsNotNull(way, $"there is something behind {gate.DisplayName}");
                foreach (MeshFilter part in way.GetComponentsInChildren<MeshFilter>())
                {
                    Vector3[] at = System.Array.ConvertAll(part.sharedMesh.vertices, v => gate.transform.InverseTransformPoint(part.transform.TransformPoint(v)));
                    int[] corners = part.sharedMesh.triangles;
                    for (int i = 0; i < corners.Length; i += 3)
                    {
                        Vector3 a = at[corners[i]], b = at[corners[i + 1]], c = at[corners[i + 2]];
                        float left = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), right = Mathf.Max(a.x, Mathf.Max(b.x, c.x)), behind = -Mathf.Max(a.z, Mathf.Max(b.z, c.z));
                        // Beside the hole a thing may go into the wall, or stand next to the house, if it does not come out into a room; over the wall nobody sees it.
                        if ((left >= _map.Half || right <= -_map.Half) && !new[] { a, b, c, (a + b + c) / 3f }.Any(p => p.y < _layout.WallHeight && InARoom(gate.transform.TransformPoint(p)))) continue;
                        if (behind < _map.From) Assert.Fail($"{way.name}: {part.name} reaches to {behind:0.00} m behind the gate, from {left:0.0} to {right:0.0} m beside its middle, where one can still stand");
                    }
                }
            }
        }

        // Whether a place is in a room, and not just in the wall round it.
        private bool InARoom(Vector3 at)
        {
            float wall = _layout.WallThickness * 0.5f - 0.05f;
            return _layout.Rooms.Any(r => Mathf.Abs(at.x - r.Center.x) < r.Size.x * 0.5f - wall && Mathf.Abs(at.z - r.Center.y) < r.Size.y * 0.5f - wall);
        }

        // Ground, and what grows on it: things stand in that.
        private static readonly HashSet<string> Ground = new HashSet<string> { "Yard", "Grass", "Lane", "Flags", "Floor", "Paving", "Landing", "Place", "Town" };
        // How far a piece may reach into something: its box is square and it is not, metres.
        private const float Touching = 0.07f;

        [TestCase("Undercity")]
        [TestCase("Manor")]
        public void NoPieceBehindAGate_StandsInAWall(string map)
        {
            Open(map);
            ExitPoint[] gates = _root.GetComponentsInChildren<ExitPoint>();
            See(gates);
            int looked = 0;
            var wrong = new List<string>();
            foreach (BoxCollider box in _root.Find("Decor").GetComponentsInChildren<BoxCollider>(true))
            {
                bool behind = gates.Any(g => g.transform.InverseTransformPoint(box.transform.position) is Vector3 at && at.z < -_map.Ends && at.z > -14f && Mathf.Abs(at.x) < 10.5f);
                if (!behind || LootRules.RoomAt(_layout, box.transform.position) != null) continue;
                looked++;
                Vector3 half = Vector3.Max(Vector3.Scale(box.size, box.transform.lossyScale) * 0.5f - Vector3.one * Touching, Vector3.one * 0.01f);
                foreach (Collider met in Physics.OverlapBox(box.transform.TransformPoint(box.center), half, box.transform.rotation))
                    if (met.name.StartsWith(WaysOut.Group) && !Ground.Contains(met.name.Substring(WaysOut.Group.Length + 1))) wrong.Add($"{box.name} at {box.transform.position} stands in {met.name} at {met.bounds.center}");
            }
            Assert.Greater(looked, 5, "pieces behind the gates");
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        // Whether there is anything where one's look ends on what was built behind the gate: on the picture of the far city there may be none, for over the roofs it lets one see the sky.
        private bool Shows(RaycastHit hit)
        {
            if (hit.transform.name != WaysOut.Group + "/Ring") return true;
            if (_farCity == null)
            {
                _farCity = new Texture2D(2, 2);
                Assert.IsTrue(_farCity.LoadImage(File.ReadAllBytes(FarCity)), FarCity);
            }
            return _farCity.GetPixelBilinear(hit.textureCoord.x, hit.textureCoord.y).a > 0.5f;
        }

        // Under the open sky one also sees the house itself from outside: a wall of it that no room lies before.
        private bool IsTheHouse(RaycastHit hit) => !float.IsInfinity(_map.Sky) && !_furniture.Contains(hit.transform) && LootRules.RoomAt(_layout, hit.point + hit.normal * 0.3f) == null;

        // Whether what one sees is a piece of furniture that stands behind this very gate, and not one of another room far off in the dark.
        private bool Stands(RaycastHit hit, ExitPoint gate)
        {
            if (!_furniture.Contains(hit.transform) || _behind == null || !(_behind.Find(gate.DisplayName) is Transform way) || way == null) return false;
            bool open = !float.IsInfinity(_map.Sky);
            return way.GetComponentsInChildren<MeshRenderer>().Where(r => open || r.name == "Floor" || r.name == "Vault" || r.name == "Landing").Any(r => r.bounds.SqrDistance(hit.point) < 1.5f * 1.5f);
        }

        // Everything drawn near the gates and behind them, as it is drawn: seen from its front only.
        private void See(ExitPoint[] gates)
        {
            Transform decor = _root.Find("Decor");
            foreach (Renderer r in _root.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly || !r.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                bool behind = _behind != null && r.transform.IsChildOf(_behind);
                if (!gates.Any(g => r.bounds.SqrDistance(g.transform.position) < (behind ? _map.Far * _map.Far : _map.Near * _map.Near))) continue;
                var copy = new GameObject(behind ? WaysOut.Group + "/" + r.name : r.name);
                _made.Add(copy);
                if (decor != null && r.transform.IsChildOf(decor)) _furniture.Add(copy.transform);
                copy.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                copy.transform.localScale = r.transform.lossyScale;
                copy.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            }
            // What stops one's step does not stop one's eyes.
            foreach (Collider c in _root.GetComponentsInChildren<Collider>()) c.enabled = false;
            Physics.SyncTransforms();
        }
    }
}
