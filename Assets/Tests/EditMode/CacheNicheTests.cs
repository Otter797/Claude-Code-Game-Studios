using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Loot;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// What is behind the picture, the bookcase, the tapestry and the loose stones of the hidden caches. Moved aside, each of
    /// them showed the bare wall it had hung on, and one wondered where the gold had been (model audit, 2026-12-25). These are
    /// the maps as they are built.
    /// </summary>
    public sealed class CacheNicheTests
    {
        // What counts as a hole: this far behind the wall's face there is still nothing, metres, over at least this area.
        private const float Behind = 0.05f, Wide = 0.35f, High = 0.25f;
        // And somewhere it is as deep as this.
        private const float Deep = 0.2f;
        // How far apart the places looked at are, metres.
        private const float Grid = 0.05f;
        // One looks from no nearer to a wall than one's body lets one stand, metres; standing up or crouched.
        private const float Body = 0.35f, Crouched = 0.9f, Standing = 1.65f;

        private Scene _scene;
        private Transform _cache;
        private Rect _hidden;       // what the thing in front of it covers of the wall, in the cache's own measure
        private float _face;        // where the wall's face is
        private readonly List<Collider> _seen = new List<Collider>();
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void Close()
        {
            Forget();
            EditorSceneManager.CloseScene(_scene, true);
        }

        private void Forget()
        {
            _made.ForEach(Object.DestroyImmediate);
            _made.Clear();
            _seen.Clear();
        }

        private void Open(string map, string cache)
        {
            _scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{map}.unity", OpenSceneMode.Additive);
            LootInteractable found = _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<LootInteractable>())
                .Single(l => l.Kind == LootKind.HiddenMechanism && l.DisplayName == cache);
            _cache = found.transform;
            Physics.SyncTransforms();

            Transform visual = _cache.Find("Visual"), door = visual.Find(LootInteractable.CaseDoorName);
            Bounds b = Gravelight.Game.ModelFit.ShownBounds(_cache, (door != null ? door : visual).gameObject);
            _hidden = Rect.MinMaxRect(b.min.x, Mathf.Max(0f, b.min.y), b.max.x, b.max.y);
            // What one bumps into is the whole wall, hole or not.
            Transform structure = _cache.parent.parent.Find("Structure");
            var straight = new Ray(_cache.TransformPoint(_hidden.center.x, _hidden.center.y, 0.6f), -_cache.forward);
            _face = float.MinValue;
            foreach (Collider c in structure.GetComponentsInChildren<Collider>())
                if (c.enabled && c.Raycast(straight, out RaycastHit hit, 2f)) _face = Mathf.Max(_face, 0.6f - hit.distance);
            Assert.Greater(_face, -1f, "there is a wall behind it");
            See();
        }

        // Everything that is drawn round the cache, as it is drawn.
        private void See()
        {
            Forget();
            var near = new Bounds(_cache.position + Vector3.up * 1.5f, Vector3.one * 7f);
            foreach (Renderer r in _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>()))
            {
                if (!r.enabled || !r.bounds.Intersects(near) || !r.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                var copy = new GameObject(r.name);
                _made.Add(copy);
                copy.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                copy.transform.localScale = r.transform.lossyScale;
                var c = copy.AddComponent<MeshCollider>();
                c.sharedMesh = filter.sharedMesh;
                _seen.Add(c);
            }
            Physics.SyncTransforms();
        }

        private float Nearest(Ray ray, float far, out string what)
        {
            float nearest = float.MaxValue;
            what = null;
            foreach (Collider c in _seen)
                if (c.Raycast(ray, out RaycastHit hit, far) && hit.distance < nearest) (nearest, what) = (hit.distance, c.name);
            return nearest;
        }

        // How far behind the wall's face one sees, straight on, at each place that was hidden.
        private Dictionary<Vector2, float> Depths()
        {
            var depths = new Dictionary<Vector2, float>();
            for (float x = _hidden.xMin + Grid * 0.5f; x < _hidden.xMax; x += Grid)
                for (float y = _hidden.yMin + Grid * 0.5f; y < _hidden.yMax; y += Grid)
                    depths[new Vector2(x, y)] = Nearest(new Ray(_cache.TransformPoint(x, y, _face + 0.12f), -_cache.forward), 3f, out _) - 0.12f;
            return depths;
        }

        [TestCase("AshfordManorGreybox", "Portrait")]
        [TestCase("AshfordManorGreybox", "Nailed portrait")]
        [TestCase("AshfordManorGreybox", "Bookshelf")]
        [TestCase("UndercityGreybox", "Loose stones")]
        [TestCase("UndercityGreybox", "Old tapestry")]
        public void AnOpenedCache_ShowsTheHoleInTheWall_ItWasHiddenIn(string map, string cache)
        {
            Open(map, cache);

            _cache.GetComponent<LootInteractable>().ShowOpened();
            See();

            Dictionary<Vector2, float> depths = Depths();
            List<Vector2> hole = depths.Where(d => d.Value > Behind).Select(d => d.Key).ToList();
            Assert.IsNotEmpty(hole, $"{depths.Count} places looked at, and the wall is whole at every one");
            Assert.GreaterOrEqual(hole.Count * Grid * Grid, Wide * High, "square metres of it");
            Assert.GreaterOrEqual(hole.Max(p => p.x) - hole.Min(p => p.x) + Grid, Wide, "metres across");
            Assert.GreaterOrEqual(hole.Max(p => p.y) - hole.Min(p => p.y) + Grid, High, "metres high");
            Assert.GreaterOrEqual(depths.Values.Max(), Deep, "metres deep");
            Assert.Less(depths.Values.Max(), 1f, "and it has a back: one does not look out through the wall");
        }

        [TestCase("AshfordManorGreybox", "Portrait")]
        [TestCase("AshfordManorGreybox", "Nailed portrait")]
        [TestCase("AshfordManorGreybox", "Bookshelf")]
        [TestCase("UndercityGreybox", "Loose stones")]
        [TestCase("UndercityGreybox", "Old tapestry")]
        public void AShutCache_GivesItsHoleAway_FromNowhereInTheRoom(string map, string cache)
        {
            Open(map, cache);
            // Where the hole is: looked for with everything that hides it out of the way.
            Transform visual = _cache.Find("Visual");
            visual.gameObject.SetActive(false);
            See();
            List<Vector2> hole = Depths().Where(d => d.Value > Behind).Select(d => d.Key).ToList();
            visual.gameObject.SetActive(true);
            See();
            Assert.IsNotEmpty(hole, "there is a hole");

            var seen = new List<string>();
            foreach (float high in new[] { Crouched, Standing })
                foreach (float off in new[] { 0.7f, 1.6f, 3f })
                    for (int turn = -75; turn <= 75; turn += 15)
                    {
                        Vector3 from = Quaternion.Euler(0f, turn, 0f) * Vector3.forward * off;
                        if (from.z < Body) continue;
                        Vector3 eye = _cache.TransformPoint(new Vector3(_hidden.center.x, high, _face) + from);
                        foreach (Vector2 p in hole)
                        {
                            Vector3 at = _cache.TransformPoint(p.x, p.y, _face - 0.02f), way = at - eye;
                            if (Nearest(new Ray(eye, way.normalized), 8f, out string what) > way.magnitude) seen.Add($"{p} from {off} m, {turn} degrees round, eyes at {high} m: {what}");
                        }
                    }
            Assert.IsEmpty(seen, seen.Count + " looks into the hole:\n" + string.Join("\n", seen.Take(20)));
        }

        [TestCase("AshfordManorGreybox", "Portrait")]
        [TestCase("AshfordManorGreybox", "Nailed portrait")]
        [TestCase("AshfordManorGreybox", "Bookshelf")]
        public void TheHole_DoesNotShowOnTheOtherSideOfTheWall(string map, string cache)
        {
            Open(map, cache);
            _cache.Find("Visual").gameObject.SetActive(false);
            See();
            Dictionary<Vector2, float> depths = Depths();
            var through = new List<string>();
            foreach (KeyValuePair<Vector2, float> d in depths.Where(d => d.Value > Behind))
            {
                // From the other side, a metre and a half beyond the wall's face, back towards the room.
                float reached = _face - 1.5f + Nearest(new Ray(_cache.TransformPoint(d.Key.x, d.Key.y, _face - 1.5f), _cache.forward), 3f, out string what);
                if (reached > _face - d.Value - 0.05f) through.Add($"{d.Key}: {what} at {reached - _face:0.00}");
            }
            Assert.IsNotEmpty(depths.Where(d => d.Value > Behind), "there is a hole");
            Assert.IsEmpty(through, string.Join("\n", through));
        }
    }
}
