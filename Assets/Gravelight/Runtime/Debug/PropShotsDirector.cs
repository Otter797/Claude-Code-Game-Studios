using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using Gravelight.Config;
using Gravelight.Enemies;
using Gravelight.Loot;
using Gravelight.Player;
using Gravelight.Raid;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Evidence for the prop models: stands the player in front of each (chest, torch, door,
    /// portcullis, winch, alchemy table, skulls, barrels, lantern, armed enemies) and saves a
    /// screenshot, then opens a chest to show its lid clip. Starts only when asked:
    /// <c>--prop-shots &lt;dir&gt;</c>, or "Gravelight > Play Prop Shots (Capture Evidence)".
    /// With <c>--prop-map UndercityGreybox</c> it goes to the Undercity first and shows that map's
    /// hidden caches and rubble instead.
    /// </summary>
    public sealed class PropShotsDirector : MonoBehaviour
    {
        /// <summary>EditorPrefs key holding the evidence directory for a requested run.</summary>
        public const string EditorRequestKey = "Gravelight.PropShots.EvidenceDir";
        /// <summary>EditorPrefs key: quit the editor when done.</summary>
        public const string EditorExitKey = "Gravelight.PropShots.ExitEditor";

        // The Undercity's scene, and the chests a brick pile and a barrel stood on (undercroft, old cells, smugglers' cache).
        private const string UndercityScene = "UndercityGreybox";
        private static readonly Vector3[] ClearedChests = { new Vector3(-4.5f, 0f, 5f), new Vector3(-29f, 0f, 4f), new Vector3(20f, 0f, 29f) };
        // The Undercity is near black: a lantern held up, this bright and reaching this far.
        private const float LanternLumens = 900f, LanternRange = 10f;
        // Ways round a piece to look for a view of it (degrees, the asked-for side first) and how far out to
        // stand (shares of the asked-for distance).
        private static readonly float[] ViewTurns = { 0f, 22.5f, -22.5f, 45f, -45f, 67.5f, -67.5f, 90f, -90f, 112.5f, -112.5f, 135f, -135f, 157.5f, -157.5f, 180f };
        private static readonly float[] ViewReach = { 1f, 0.75f, 1.3f };
        private const float EyeHeight = 1.6f;
        // How far under the feet a floor may be for a spot to count as somewhere to stand.
        private const float FloorReach = 0.4f;

        private readonly StringBuilder _log = new StringBuilder();
        private string _dir;
        private bool _exitEditor;
        private FighterController _fighter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string dir = Arg("--prop-shots");
            bool exitEditor = false;
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(dir) && UnityEditor.EditorPrefs.HasKey(EditorRequestKey))
            {
                dir = UnityEditor.EditorPrefs.GetString(EditorRequestKey);
                exitEditor = UnityEditor.EditorPrefs.GetBool(EditorExitKey, false);
                UnityEditor.EditorPrefs.DeleteKey(EditorRequestKey);
                UnityEditor.EditorPrefs.DeleteKey(EditorExitKey);
            }
#endif
            if (string.IsNullOrEmpty(dir)) return;
            var director = new GameObject(nameof(PropShotsDirector)).AddComponent<PropShotsDirector>();
            director._dir = dir;
            director._exitEditor = exitEditor;
        }

        private static string Arg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }

        private IEnumerator Start()
        {
            // Another map than the one the game starts in: go there first, keeping this object.
            string map = Arg("--prop-map");
            if (!string.IsNullOrEmpty(map) && SceneManager.GetActiveScene().name != map)
            {
                DontDestroyOnLoad(gameObject);
                SceneManager.LoadScene(map);
                yield return null;
                yield return null;
            }
            var raid = FindFirstObjectByType<RaidSession>();
            _fighter = FindFirstObjectByType<FighterController>();
            if (raid == null || _fighter == null)
            {
                Debug.LogError("[Gravelight] Prop shots: open AshfordManorGreybox first.");
                Finish();
                yield break;
            }
            Directory.CreateDirectory(_dir);
            // Everything that a raid may hide is collected first, so every prop can be shown.
            LockedChest[] chests = FindObjectsByType<LockedChest>(FindObjectsSortMode.None);
            BanditAI[] enemies = FindObjectsByType<BanditAI>(FindObjectsSortMode.None);
            var input = new ScriptedFighterInput();
            _fighter.SetInput(input);
            raid.BeginEphemeralRaid(Core.PlayerClass.Fighter);
            _fighter.SetInput(input);
            foreach (LockedChest c in chests) c.gameObject.SetActive(true);
            foreach (BanditAI b in enemies)
            {
                if (raid.Hunters.Contains(b)) continue;
                b.gameObject.SetActive(true);
                b.enabled = false;
            }
            yield return new WaitForSeconds(1f);

            if (SceneManager.GetActiveScene().name == UndercityScene)
            {
                yield return UndercityShots(raid, chests);
                File.WriteAllText(Path.Combine(_dir, "prop-shots-undercity-log.txt"), _log.ToString());
                yield return new WaitForSecondsRealtime(0.5f);
                Finish();
                yield break;
            }

            LockedChest chest = chests.OrderBy(c => c.name).Skip(1).First();   // one in a lit room
            yield return View("props-01-chest", chest.transform, chest.transform.forward * 2.0f + chest.transform.right * 0.6f, 0.35f);
            GameObject torch = GameObject.Find("Torch_Great Hall_0");
            if (torch != null) yield return View("props-02-wall-torch", torch.transform, torch.transform.forward * 1.5f + torch.transform.right * 0.7f, 0.2f);
            LockedDoor door = raid.Doors.FirstOrDefault();
            if (door != null) yield return View("props-03-postern-door", door.transform, new Vector3(-0.5f, 0f, -2.6f), 1.3f);
            var portcullis = FindFirstObjectByType<Portcullis>();
            if (portcullis != null) yield return View("props-04-portcullis", portcullis.transform, new Vector3(-1.5f, 0f, -4.5f), 1.5f);
            yield return Loot(raid, LootKind.Winch, "props-05-winch", 2.2f, 0.7f);
            yield return Loot(raid, LootKind.AlchemistSeal, "props-06-alchemy-table", 2.4f, 0.7f);
            yield return Loot(raid, LootKind.RitualSkulls, "props-07-ritual-skulls", 1.6f, 0.85f);
            GameObject barrel = GameObject.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None)
                .Where(b => b.name == "Barrel").OrderBy(b => (b.transform.position - new Vector3(-10.9f, 0f, -7.1f)).sqrMagnitude)
                .Select(b => b.gameObject).FirstOrDefault();
            if (barrel != null) yield return View("props-08-barrels", barrel.transform, new Vector3(2.2f, 0f, -2.2f), 0.45f);
            GameObject crate = GameObject.Find("Crate");
            if (crate != null)
                yield return View("props-09-crate", crate.transform, ClearView(crate.transform, crate.transform.position + Vector3.up * 0.2f, new Vector3(1.7f, 0f, 1.7f)), 0.2f);
            GameObject lantern = GameObject.Find("Lantern0");
            if (lantern != null)
                yield return View("props-10-exit-lantern", lantern.transform,
                    ClearView(lantern.transform, lantern.transform.position + Vector3.up * 0.2f, lantern.transform.forward * 1.6f + lantern.transform.right * 0.6f), 0.2f);
            BanditAI skeleton = enemies.FirstOrDefault(b => b.Config != null && b.Config.Kind == EnemyKind.Skeleton);
            if (skeleton != null) yield return View("props-11-skeleton-sword-shield", skeleton.transform, skeleton.transform.forward * 2.6f + skeleton.transform.right * -0.9f, 1.1f);
            BanditAI bandit = enemies.FirstOrDefault(b => b.Config != null && b.Config.Kind == EnemyKind.Bandit && !b.IsAsleep);
            if (bandit != null) yield return View("props-12-bandit-sword", bandit.transform, bandit.transform.forward * 2.4f + bandit.transform.right * 0.9f, 1.2f);

            // The loot props that were plain shapes, and decor that drew wrong: black metal, blacked-out
            // or blank pictures, a broom standing on its bristles, armour with its arms out.
            yield return Loot(raid, LootKind.RuneVault, "loot-01-warded-vault", 3.4f, 1.3f);
            yield return Loot(raid, LootKind.CursedRelic, "loot-02-cursed-relic", 2.0f, 1.1f);
            yield return Loot(raid, LootKind.HiddenMechanism, "loot-03-portrait", 2.4f, 1.7f);
            yield return Loot(raid, LootKind.TrappedChest, "loot-04-trapped-coffer", 1.9f, 0.5f);
            yield return Loot(raid, LootKind.PuzzleBox, "loot-05-puzzle-box", 0.8f, 0.92f);   // shut: it stood open before it was solved
            yield return Decor("decor-01-goblets", "goblets", 1.0f, 0.1f, 1.0f);
            yield return Decor("decor-02-brass-pot", "brass_pot", 1.0f, 0.1f, -1.0f);   // from the hall's side: the wall is on the other
            yield return Decor("decor-03-mirror", "mirror", 2.0f, 0.55f);
            yield return Decor("decor-04-portrait", "frame_old_man", 1.6f, 0.55f);
            yield return Decor("decor-05-frame-wide", "frame_wide", 2.0f, 0.4f);
            yield return Decor("decor-06-broom", "broom", 2.2f, 0.7f);
            yield return Decor("decor-07-armour", "armour", 2.6f, 1.0f);
            yield return Decor("decor-08-globe", "globe", 1.1f, 0.2f, 0.9f);
            yield return Decor("decor-09-book-pile-desk", "book_pile_a", 0.9f, 0.1f, 0.5f, findView: true);   // the desk stands among shelves
            yield return Decor("decor-10-book-pile-floor", "book_pile_b", 1.3f, 0.2f, 0.6f);
            yield return Decor("decor-11-stone-heap", "stone_heap", 2.2f, 0.25f, 0.7f);
            // The Crypt's rocks: the Gatehouse's lie round the foot of the war banner, inside its collider.
            yield return Decor("decor-12-loose-rocks", "rocks_moss_b", 2.2f, 0.2f, 0.7f, findView: true);

            yield return Treasures("props", 16);

            // The chest's own opening clip.
            Time.timeScale = 1f;
            LookFrom(chest.transform.position + chest.transform.forward * 2.0f + chest.transform.right * 0.6f, chest.transform.position + Vector3.up * 0.35f);
            chest.SetContents(40, null);
            chest.Open(raid.Carry);
            yield return new WaitForSeconds(3.9f);
            Log($"Chest opened: {chest.IsOpen}.");
            yield return Shot("props-13-chest-open");
            // What each thing that opens looks like once it is open.
            foreach ((LootKind kind, string called, string shot, float away, float aside, float high) in new[]
                {
                    (LootKind.Safe, null, "props-22-safe-open", 1.7f, -0.35f, 0.55f), (LootKind.RuneVault, null, "props-23-vault-open", 3.2f, 0.6f, 1.3f),
                    (LootKind.HiddenMechanism, "Portrait", "props-24-portrait-open", 2.4f, 0.5f, 1.6f), (LootKind.HiddenMechanism, "Bookshelf", "props-25-bookshelf-open", 3.4f, 0.8f, 1.2f),
                    (LootKind.TrappedChest, null, "props-30-coffer-open", 1.5f, 0.7f, 0.65f), (LootKind.PuzzleBox, null, "props-32-puzzle-box-open", 0.8f, 0.3f, 0.92f),
                    (LootKind.CursedRelic, null, "props-33-relic-taken", 1.7f, 0.5f, 1.0f),
                })
            {
                LootInteractable thing = raid.LootSpots.FirstOrDefault(l => l != null && l.Kind == kind && (called == null || l.DisplayName == called));
                if (thing == null) continue;
                thing.ShowOpened();
                yield return View(shot, thing.transform, thing.transform.forward * away + thing.transform.right * aside, high);
                if (kind == LootKind.TrappedChest) yield return View("props-31-coffer-inside", thing.transform, thing.transform.forward * 0.7f, 0.5f);
            }
            // A clue, on the floor where it was dropped.
            ClueNote clue = raid.LootSpots.Where(l => l != null && l.Clue != null).Select(l => l.Clue).FirstOrDefault();
            if (clue != null) yield return View("props-26-clue-note", clue.transform, ClearView(clue.transform, clue.transform.position, clue.transform.forward * 1.0f), 0f);
            // The postern from the treasury, then open, from both sides.
            if (door != null)
            {
                yield return View("props-27-postern-back", door.transform, new Vector3(1.0f, 0f, 3.2f), 1.3f);
                door.Open(door.transform.position + new Vector3(0f, 0f, -1.5f));
                yield return new WaitForSeconds(1f);
                yield return View("props-28-postern-open", door.transform, new Vector3(1.0f, 0f, -2.2f), 1.3f);
                yield return View("props-29-postern-open-back", door.transform, new Vector3(1.6f, 0f, 3.2f), 1.3f);
            }
            // The sword in a swing.
            LookFrom(new Vector3(0f, 0f, -20f), new Vector3(0f, 1.4f, -10f));
            yield return new WaitForSeconds(0.3f);
            yield return Shot("props-14-sword-idle");
            input.PressAttack();
            yield return new WaitForSeconds(0.22f);
            yield return Shot("props-15-sword-swing");

            File.WriteAllText(Path.Combine(_dir, "prop-shots-log.txt"), _log.ToString());
            yield return new WaitForSecondsRealtime(0.5f);
            Finish();
        }

        // The Undercity's hidden caches and rubble: a rug on the wall and a heap of stones where a gilt picture
        // hung twice, rubble that was a scan of bricks on its own patch of ground, and the chests it stood on.
        private IEnumerator UndercityShots(RaidSession raid, LockedChest[] chests)
        {
            // The Undercity's corners are unlit: a light carried along, set up as the map's own lights are
            // (a light with no HDRP data of its own lights nothing in the built game).
            var lantern = new GameObject("PropShotLantern").AddComponent<Light>();
            lantern.type = LightType.Point;
            lantern.lightUnit = LightUnit.Lumen;
            lantern.intensity = LightUnitUtils.LumenToCandela(LanternLumens, LightUnitUtils.SphereSolidAngle);   // set in candela, whatever its unit
            lantern.color = new Color(1f, 0.78f, 0.55f);
            lantern.range = LanternRange;
            lantern.shadows = LightShadows.None;
            lantern.gameObject.AddComponent<HDAdditionalLightData>();
            lantern.transform.SetParent(_fighter.transform, false);
            lantern.transform.localPosition = new Vector3(0.5f, 2f, 0f);

            LootInteractable rug = raid.LootSpots.FirstOrDefault(l => l != null && l.DisplayName == "Old tapestry");
            LootInteractable stones = raid.LootSpots.FirstOrDefault(l => l != null && l.DisplayName == "Loose stones");
            if (rug != null) yield return View("undercity-01-old-tapestry", rug.transform, rug.transform.forward * 3.0f + rug.transform.right * 0.7f, 1.5f);
            if (stones != null) yield return View("undercity-02-loose-stones", stones.transform, stones.transform.forward * 2.6f + stones.transform.right * 0.9f, 0.3f);
            yield return Decor("undercity-03-stone-heap", "stone_heap", 2.4f, 0.3f, 0.7f, findView: true);
            yield return Decor("undercity-04-loose-rocks", "rocks_moss_b", 2.6f, 0.2f, 0.7f, findView: true);
            yield return Decor("undercity-05-wine-barrel", "wine_barrel", 2.6f, 0.5f, 0.9f, findView: true);
            int n = 6;
            foreach (Vector3 spot in ClearedChests)
            {
                LockedChest chest = chests.OrderBy(c => (c.transform.position - spot).sqrMagnitude).FirstOrDefault();
                if (chest != null)
                    yield return View($"undercity-{n++:00}-chest-clear", chest.transform,
                        ClearView(chest.transform, chest.transform.position + Vector3.up * 0.35f, chest.transform.forward * 2.6f + chest.transform.right * 1.0f), 0.35f);
            }
            // Opened: the heap is dragged aside along its wall, the rug swings on its hinge.
            if (stones != null)
            {
                stones.ShowOpened();
                yield return View("undercity-09-loose-stones-opened", stones.transform, stones.transform.forward * 2.6f + stones.transform.right * 0.9f, 0.3f);
            }
            if (rug != null)
            {
                rug.ShowOpened();
                yield return View("undercity-10-old-tapestry-opened", rug.transform, rug.transform.forward * 3.0f + rug.transform.right * 0.7f, 1.5f);
            }
            yield return Treasures("undercity", 11);
            // What hangs or stands against a wall, from beside it: from there air behind it shows (it was 35 cm once).
            GameObject torch = GameObject.Find("Torch_Undercroft_0");
            if (torch != null) yield return View("undercity-19-wall-torch-side", torch.transform, torch.transform.forward * 0.5f + torch.transform.right * 1.8f, 0.3f);
            foreach ((LootKind kind, string shot, float high) in new[]
                {
                    (LootKind.RuneVault, "undercity-20-vault-side", 1.3f), (LootKind.Safe, "undercity-21-strongbox-side", 0.5f), (LootKind.AlchemistSeal, "undercity-22-alchemy-table-side", 0.5f),
                    (LootKind.TrappedChest, "undercity-23-coffer-side", 0.4f), (LootKind.RitualSkulls, "undercity-24-skulls-side", 0.7f),
                })
            {
                LootInteractable thing = raid.LootSpots.FirstOrDefault(l => l != null && l.Kind == kind);
                if (thing == null) continue;
                Transform t = thing.transform;
                yield return View(shot, t, ClearView(t, t.position + Vector3.up * high, t.forward * 1.1f + t.right * 2.2f), high);
            }
            yield return Decor("undercity-25-weapon-rack", "weapon_rack", 2.2f, 1.1f, 2.2f, findView: true);
            yield return Decor("undercity-26-armour", "armour", 1.6f, 1.0f, 1.6f, findView: true);
            yield return Decor("undercity-27-candelabra", "candelabra", 1.3f, 1.35f, 0.6f, findView: true);
            foreach ((LootKind kind, string shot, float high) in new[]
                {
                    (LootKind.TrappedChest, "undercity-28-coffer-open", 0.65f), (LootKind.PuzzleBox, "undercity-29-puzzle-box-open", 0.92f), (LootKind.CursedRelic, "undercity-30-relic-taken", 1.0f),
                })
            {
                LootInteractable thing = raid.LootSpots.FirstOrDefault(l => l != null && l.Kind == kind);
                if (thing == null) continue;
                Transform t = thing.transform;
                thing.ShowOpened();
                yield return View(shot, t, ClearView(t, t.position + Vector3.up * high, t.forward * 1.2f + t.right * 0.7f), high);
            }
        }

        // Every loose treasure, close up with a narrow lens (the small ones are 3 cm); the pictures are numbered from "first".
        private IEnumerator Treasures(string prefix, int first)
        {
            Camera cam = Camera.main;
            float fov = cam != null ? cam.fieldOfView : 60f;
            Transform[] treasures = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(t => t.name.StartsWith("Treasure_")).OrderBy(t => t.name).ToArray();
            Log($"Loose treasure spots: {treasures.Length}.");
            int n = first;
            foreach (Transform t in treasures)
            {
                t.gameObject.SetActive(true);
                string id = t.name.Substring("Treasure_".Length);
                Renderer[] rs = t.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                Bounds b = rs[0].bounds;
                foreach (Renderer r in rs) b.Encapsulate(r.bounds);
                float h = Mathf.Max(b.size.y, Mathf.Max(b.size.x, b.size.z) * 0.6f);
                MeshFilter mf = rs[0].GetComponent<MeshFilter>();
                if (cam != null) cam.fieldOfView = Mathf.Clamp(h * 140f, 6f, 30f);
                Log($"{id}: {rs.Length} renderer(s), first mesh {(mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "?")}, size {b.size.x:0.000} x {b.size.y:0.000} x {b.size.z:0.000} m");
                // The first of eight directions with somewhere to stand and a clear line from the eyes to the item. (One beside a
                // wall was once looked at from behind it, where there is no floor: a black picture, 2026-12-26.)
                Vector3 away = t.forward * 1.1f;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 o = Quaternion.Euler(0f, k * 45f + 20f, 0f) * (t.forward * 1.1f);
                    Vector3 eye = new Vector3(t.position.x + o.x, 1.6f, t.position.z + o.z);
                    if (!CanStand(eye) || !Sees(eye, b.center, t)) continue;
                    away = o;
                    break;
                }
                yield return View($"{prefix}-{n++}-treasure-{id.Replace('_', '-')}", t, away, b.center.y - t.position.y);
            }
            if (cam != null) cam.fieldOfView = fov;
        }

        private IEnumerator Loot(RaidSession raid, LootKind kind, string name, float distance, float lookHeight)
        {
            LootInteractable loot = raid.LootSpots.FirstOrDefault(l => l != null && l.Kind == kind);
            if (loot == null) yield break;
            yield return View(name, loot.transform, loot.transform.forward * distance + loot.transform.right * 0.5f, lookHeight);
        }

        // The first decor piece called "id", from its front; "side" steps the camera sideways. With "findView" the
        // camera goes round the piece until it sees it: a piece in a corner can have its front to the wall.
        private IEnumerator Decor(string name, string id, float distance, float lookHeight, float side = 0.4f, bool findView = false)
        {
            GameObject decor = GameObject.Find("Decor");
            Transform piece = decor != null ? decor.transform.Find(id) : null;
            if (piece == null)
            {
                Log($"{name}: no decor called {id}.");
                yield break;
            }
            Vector3 offset = piece.forward * distance + piece.right * side;
            if (findView) offset = ClearView(piece, piece.position + Vector3.up * lookHeight, offset);
            yield return View(name, piece, offset, lookHeight);
        }

        // Where to stand to see "target": "preferred" (an offset from it) if there is room to stand there and
        // nothing but the target itself is between the eyes and any of its marks; else the way round it, and
        // the distance out, that shows the most of them. A camera set by a piece's own front can end up behind
        // the wall it backs onto, and a piece in a corner has its neighbours standing in front of it.
        private Vector3 ClearView(Transform target, Vector3 lookAt, Vector3 preferred)
        {
            Vector3[] marks = Marks(target, lookAt);
            Vector3 best = preferred;
            int bestSeen = -1;   // so that somewhere to stand, even with nothing in sight, beats a spot in a wall
            string bestWay = "nowhere round it to stand: as asked";
            foreach (float reach in ViewReach)
                foreach (float turn in ViewTurns)
                {
                    Vector3 offset = Quaternion.Euler(0f, turn, 0f) * (preferred * reach);
                    var eye = new Vector3(target.position.x + offset.x, EyeHeight, target.position.z + offset.z);
                    if (!CanStand(eye)) continue;
                    int seen = 0;
                    foreach (Vector3 mark in marks)
                        if (Sees(eye, mark, target)) seen++;
                    if (seen <= bestSeen) continue;
                    bestSeen = seen;
                    best = offset;
                    bestWay = $"turned {turn:0.#} degrees at {reach:0.##} of the distance";
                    if (seen == marks.Length)
                    {
                        if (turn != 0f || reach != 1f) Log($"View of {target.name}: {bestWay}.");
                        return best;
                    }
                }
            Log($"View of {target.name}: {Mathf.Max(bestSeen, 0)} of its {marks.Length} marks can be seen at best; {bestWay}.");
            return best;
        }

        // Points on a piece that a view of it should show: where the camera looks, the middle of what the
        // piece draws and its four upper corners, each pulled in toward the middle.
        private static Vector3[] Marks(Transform target, Vector3 lookAt)
        {
            Renderer[] parts = target.GetComponentsInChildren<Renderer>();
            if (parts.Length == 0) return new[] { lookAt };
            Bounds b = parts[0].bounds;
            foreach (Renderer r in parts) b.Encapsulate(r.bounds);
            Vector3 c = b.center, e = b.extents * 0.6f;
            return new[]
            {
                lookAt, c,
                c + new Vector3(e.x, e.y, e.z), c + new Vector3(-e.x, e.y, e.z), c + new Vector3(e.x, e.y, -e.z), c + new Vector3(-e.x, e.y, -e.z),
            };
        }

        // Whether the player could stand with their eyes at "eye": a floor underfoot and nothing where the body
        // goes. Past the edge of a map there is nothing to bump into, but nothing to stand on either
        // (tour of 2026-12-25: two Undercity pictures were taken from out in the haze).
        private bool CanStand(Vector3 eye)
        {
            if (!Physics.Raycast(eye, Vector3.down, EyeHeight + FloorReach, ~0, QueryTriggerInteraction.Ignore)) return false;
            foreach (Collider c in Physics.OverlapSphere(new Vector3(eye.x, 0.9f, eye.z), 0.3f, ~0, QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(_fighter.transform)) return false;
            return true;
        }

        // Whether nothing but the target itself stands between the eyes and a point on it. Looked for both
        // ways: a wall drawn on one side only stops a ray from the room it faces, not one from behind it.
        private bool Sees(Vector3 eye, Vector3 mark, Transform target) => Clear(eye, mark, target) && Clear(mark, eye, target);

        private bool Clear(Vector3 from, Vector3 to, Transform target)
        {
            Vector3 way = to - from;
            foreach (RaycastHit hit in Physics.RaycastAll(from, way.normalized, Mathf.Max(0f, way.magnitude - 0.02f), ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(target) && !hit.transform.IsChildOf(_fighter.transform)) return false;
            return true;
        }

        // A new view gets this long and at least this many drawn frames before its picture, for the exposure and
        // the prompt to catch up. Time alone was not enough: one long frame on the first look after a build ate
        // the whole wait, and that picture came out black (the ritual skulls, 2026-12-24).
        private const float SettleSeconds = 1.0f;
        private const int SettleFrames = 30;

        private static IEnumerator Settle()
        {
            float until = Time.realtimeSinceStartup + SettleSeconds;
            for (int frames = 0; frames < SettleFrames || Time.realtimeSinceStartup < until; frames++) yield return null;
        }

        private IEnumerator View(string name, Transform target, Vector3 offset, float lookHeight)
        {
            Time.timeScale = 1f;
            LookFrom(target.position + offset, target.position + Vector3.up * lookHeight);
            yield return Settle();
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(0.15f);
            Log($"{name}: {target.name} at {target.position}, seen from {_fighter.transform.position + Vector3.up * EyeHeight}");
            yield return Shot(name);
            Time.timeScale = 1f;
        }

        private void LookFrom(Vector3 position, Vector3 target)
        {
            var cc = _fighter.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            _fighter.transform.position = new Vector3(position.x, 0f, position.z);
            if (cc != null) cc.enabled = true;
            Physics.SyncTransforms();
            Vector3 eyes = _fighter.transform.position + Vector3.up * EyeHeight;
            Vector3 d = target - eyes;
            _fighter.SetViewAngles(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, name + ".png"));
            Log($"Screenshot {name}.png");
            yield return new WaitForSecondsRealtime(0.2f);
        }

        private void Log(string line)
        {
            _log.AppendLine(line);
            Debug.Log("[Gravelight prop shots] " + line);
        }

        private void Finish()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            if (_exitEditor) UnityEditor.EditorApplication.Exit(0);
            else UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
