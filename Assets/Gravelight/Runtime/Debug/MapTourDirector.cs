using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Gravelight.Config;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Raid;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Evidence for any raid map built from a layout: an overhead plan with the roofs lifted off,
    /// then a first-person view from inside every named room and one tunnel, with the enemies held
    /// still. File names start with the prefix given. Starts only when asked:
    /// <c>--map-tour &lt;dir&gt;</c>, or the map's "Play Tour" menu. <c>--map-tour-scene UndercityGreybox</c>
    /// goes to that map first: the built game always starts in the manor.
    /// </summary>
    public sealed class MapTourDirector : MonoBehaviour
    {
        /// <summary>EditorPrefs key holding the evidence directory for a requested run.</summary>
        public const string EditorRequestKey = "Gravelight.MapTour.EvidenceDir";
        /// <summary>EditorPrefs key: quit the editor when done.</summary>
        public const string EditorExitKey = "Gravelight.MapTour.ExitEditor";
        /// <summary>EditorPrefs key: the file name prefix ("undercity").</summary>
        public const string EditorPrefixKey = "Gravelight.MapTour.Prefix";

        private readonly StringBuilder _log = new StringBuilder();
        private string _dir;
        private string _prefix = "map";
        private bool _exitEditor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string dir = Arg("--map-tour");
            string prefix = Arg("--map-tour-prefix") ?? "map";
            bool exitEditor = false;
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(dir) && UnityEditor.EditorPrefs.HasKey(EditorRequestKey))
            {
                dir = UnityEditor.EditorPrefs.GetString(EditorRequestKey);
                exitEditor = UnityEditor.EditorPrefs.GetBool(EditorExitKey, false);
                prefix = UnityEditor.EditorPrefs.GetString(EditorPrefixKey, prefix);
                UnityEditor.EditorPrefs.DeleteKey(EditorRequestKey);
                UnityEditor.EditorPrefs.DeleteKey(EditorExitKey);
                UnityEditor.EditorPrefs.DeleteKey(EditorPrefixKey);
            }
#endif
            if (string.IsNullOrEmpty(dir)) return;
            var director = new GameObject(nameof(MapTourDirector)).AddComponent<MapTourDirector>();
            director._dir = dir;
            director._prefix = prefix;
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
            string map = Arg("--map-tour-scene");
            if (!string.IsNullOrEmpty(map) && SceneManager.GetActiveScene().name != map)
            {
                DontDestroyOnLoad(gameObject);
                SceneManager.LoadScene(map);
                yield return null;
                yield return null;
            }
            var raid = FindFirstObjectByType<RaidSession>();
            var fighter = FindFirstObjectByType<FighterController>();
            var nav = FindFirstObjectByType<ManorNavigator>();
            if (raid == null || fighter == null || nav == null || nav.Layout == null)
            {
                Debug.LogError("[Gravelight] Map tour: this scene is not a raid map.");
                Finish();
                yield break;
            }
            Directory.CreateDirectory(_dir);
            ManorConfig layout = nav.Layout;
            LockedChest[] chests = FindObjectsByType<LockedChest>(FindObjectsSortMode.None);
            BanditAI[] enemies = FindObjectsByType<BanditAI>(FindObjectsSortMode.None);
            var input = new ScriptedFighterInput();
            fighter.SetInput(input);
            raid.BeginEphemeralRaid(Core.PlayerClass.Fighter);
            fighter.SetInput(input);
            foreach (LockedChest c in chests) c.gameObject.SetActive(true);
            foreach (BanditAI b in enemies)
            {
                if (raid.Hunters.Contains(b)) continue;
                b.gameObject.SetActive(true);
                b.enabled = false;
            }
            Log($"{raid.CurrentMapName}: {layout.Rooms.Length} cells, {layout.Doors.Length} doors, {layout.Exits.Length} exits, "
                + $"{chests.Length} chest spots, {enemies.Length - raid.Hunters.Count} enemies, {raid.LootSpots.Count} loot spots; "
                + $"unlinked doors {nav.Graph.UnlinkedDoors.Count}.");
            yield return new WaitForSeconds(1f);

            // 1. The plan from above, roofs off, lit evenly so the layout reads.
            var roofs = FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("Roof_")).Select(t => t.gameObject).ToList();
            foreach (GameObject roof in roofs) roof.SetActive(false);
            float minX = layout.Rooms.Min(r => r.Center.x - r.Size.x * 0.5f), maxX = layout.Rooms.Max(r => r.Center.x + r.Size.x * 0.5f);
            float minZ = layout.Rooms.Min(r => r.Center.y - r.Size.y * 0.5f), maxZ = layout.Rooms.Max(r => r.Center.y + r.Size.y * 0.5f);
            var camGo = new GameObject("PlanCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.depth = 50f;
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max((maxZ - minZ) * 0.5f, (maxX - minX) * 0.5f / cam.aspect) + 3f;
            cam.farClipPlane = 200f;
            camGo.transform.SetPositionAndRotation(new Vector3((minX + maxX) * 0.5f, 80f, (minZ + maxZ) * 0.5f), Quaternion.LookRotation(Vector3.down, Vector3.forward));
            var sunGo = new GameObject("PlanLight");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.lightUnit = UnityEngine.Rendering.LightUnit.Lux;
            sun.intensity = 4f;
            sun.shadows = LightShadows.None;
            sunGo.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>().volumetricDimmer = 0f;
            var fogs = new List<UnityEngine.Rendering.HighDefinition.Fog>();
            foreach (UnityEngine.Rendering.Volume volume in FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None))
                if (volume.profile != null && volume.profile.TryGet(out UnityEngine.Rendering.HighDefinition.Fog fog) && fog.active) { fog.active = false; fogs.Add(fog); }
            sunGo.transform.rotation = Quaternion.Euler(75f, 20f, 0f);
            yield return new WaitForSeconds(0.6f);
            yield return Shot($"{_prefix}-00-plan");
            Destroy(camGo);
            Destroy(sunGo);
            foreach (UnityEngine.Rendering.HighDefinition.Fog fog in fogs) fog.active = true;
            foreach (GameObject roof in roofs) roof.SetActive(true);
            yield return null;

            // 2. Inside each named room, looking across it from a corner; then one tunnel.
            int index = 1;
            var seen = new HashSet<string>();
            foreach (ManorRoom room in layout.Rooms)
            {
                bool tunnel = layout.UnlitRooms != null && Array.IndexOf(layout.UnlitRooms, room.Name) >= 0;
                if (!seen.Add(room.Name)) continue;
                Vector3 centre = new Vector3(room.Center.x, 0f, room.Center.y);
                Vector3 stand = tunnel ? centre : centre + new Vector3(-room.Size.x * 0.5f + 1.6f, 0f, -room.Size.y * 0.5f + 1.6f);
                Vector3 along = Vector3.forward;
                foreach (Vector3 dir in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
                    if (!string.IsNullOrEmpty(nav.RoomName(centre + dir * (Mathf.Max(room.Size.x, room.Size.y) * 0.5f + 1f)))) { along = dir; break; }
                Vector3 look = tunnel ? centre + along * 5f + Vector3.up * 1.3f : centre + new Vector3(1.5f, 1.2f, 1.5f);
                var cc = fighter.GetComponent<CharacterController>();
                cc.enabled = false;
                fighter.transform.position = stand;
                cc.enabled = true;
                Vector3 d = look - (stand + Vector3.up * 1.6f);
                fighter.SetViewAngles(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
                Time.timeScale = 1f;
                yield return new WaitForSecondsRealtime(1.1f);
                Time.timeScale = 0f;
                yield return new WaitForSecondsRealtime(0.15f);
                string slug = new string(room.Name.ToLowerInvariant().Select(ch => char.IsLetterOrDigit(ch) ? ch : '-').ToArray()).Trim('-');
                yield return Shot($"{_prefix}-{index++:00}-{slug}");
            }
            // 2b. The first thief close up, standing and then frozen mid-stab, when the map has one.
            BanditAI thief = enemies.FirstOrDefault(b => b != null && b.Config != null && b.Config.Kind == EnemyKind.Thief);
            if (thief != null)
            {
                var cc = fighter.GetComponent<CharacterController>();
                Vector3 stand = thief.transform.position + thief.transform.forward * 2.2f;
                cc.enabled = false;
                fighter.transform.position = new Vector3(stand.x, thief.transform.position.y, stand.z);
                cc.enabled = true;
                Vector3 d = thief.transform.position + Vector3.up * 1.15f - (fighter.transform.position + Vector3.up * 1.6f);
                fighter.SetViewAngles(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
                var light = new GameObject("ThiefShotLight").AddComponent<Light>();   // the Undercity is near black: a lantern held up
                light.type = LightType.Point;
                light.range = 6f;
                light.intensity = 600f;
                light.transform.position = fighter.transform.position + Vector3.up * 2f + fighter.transform.right * 0.6f;
                Time.timeScale = 1f;
                yield return new WaitForSecondsRealtime(1f);
                Time.timeScale = 0f;
                Animation anim = thief.GetComponentInChildren<Animation>();
                float top = float.MinValue;
                foreach (SkinnedMeshRenderer r in thief.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var baked = new Mesh();
                    r.BakeMesh(baked, true);
                    foreach (Vector3 v in baked.vertices) top = Mathf.Max(top, r.transform.TransformPoint(v).y);
                    Destroy(baked);
                }
                foreach (Transform t in thief.GetComponentsInChildren<Transform>())
                    if (t.name == "Hips" || t.name == "Armature" || t.name.StartsWith("Body_") || t.parent == thief.transform)
                        Log($"  thief part {t.name}: world y {t.position.y - thief.transform.position.y:0.00}, lossy scale {t.lossyScale.x:0.000}, local scale {t.localScale.x:0.000}");
                Log($"Thief stands {top - thief.transform.position.y:0.00} m tall (vertex top over its feet), {Vector3.Distance(fighter.transform.position, thief.transform.position):0.00} m from the camera.");
                Log($"Thief: {thief.Config.DisplayName}, health {thief.Health.Max}, model {(anim != null ? "posed" : "missing (greybox)")}, "
                    + $"attacks {string.Join(", ", thief.Config.Attacks.Select(a => $"{a.Name} reach {a.Reach:0.00} m clip {a.Clip} lands {a.ClipStrikeTime:0.00}s"))}.");
                yield return Shot($"{_prefix}-{index++:00}-thief");
                if (anim != null && thief.Config.Attacks.Length > 0)
                {
                    foreach (EnemyAttack a in thief.Config.Attacks)
                    {
                        AnimationState state = null;
                        foreach (AnimationState s in anim) if (!string.IsNullOrEmpty(a.Clip) && s.name.EndsWith(a.Clip)) state = s;
                        if (state == null) continue;
                        foreach (AnimationState s in anim) { s.enabled = false; s.weight = 0f; }
                        state.enabled = true;
                        state.weight = 1f;
                        state.time = a.ClipStrikeTime;
                        anim.Sample();
                        yield return new WaitForEndOfFrame();
                        string slug = new string(a.Name.ToLowerInvariant().Select(ch => char.IsLetterOrDigit(ch) ? ch : '-').ToArray());
                        yield return Shot($"{_prefix}-{index++:00}-thief-{slug}");
                    }
                }
                Destroy(light.gameObject);
                Time.timeScale = 1f;
            }

            // 3. Free loot: one barrel and two loose treasures, close up with their prompts, then taken.
            foreach (TreasurePickup p in raid.Pickups) p.SetPresent(true);
            var closeUps = new List<(Component what, Vector3 point, string name)>();
            if (raid.Barrels.Count > 0) closeUps.Add((raid.Barrels[0], raid.Barrels[0].InteractPoint, "barrel"));
            for (int i = 0; i < raid.Pickups.Count && i < 2; i++) closeUps.Add((raid.Pickups[i], raid.Pickups[i].InteractPoint, "treasure-" + raid.Pickups[i].ItemId.Replace('_', '-')));
            foreach ((Component what, Vector3 point, string name) in closeUps)
            {
                string roomName = nav.RoomName(point);
                ManorRoom home = layout.Rooms.First(r => r.Name == roomName && Mathf.Abs(point.x - r.Center.x) <= r.Size.x * 0.5f && Mathf.Abs(point.z - r.Center.y) <= r.Size.y * 0.5f);
                Vector3 flat = new Vector3(point.x, 0f, point.z);
                Vector3 stand = Vector3.MoveTowards(flat, new Vector3(home.Center.x, 0f, home.Center.y), 1.5f);
                var cc = fighter.GetComponent<CharacterController>();
                cc.enabled = false;
                fighter.transform.position = stand;
                cc.enabled = true;
                Vector3 d = point - (stand + Vector3.up * 1.6f);
                fighter.SetViewAngles(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
                Time.timeScale = 1f;
                yield return new WaitForSecondsRealtime(0.8f);
                Log($"Looking at {name}: target is {(raid.Target != null ? raid.Target.name : "nothing")}.");
                yield return Shot($"{_prefix}-{index++:00}-{name}");
                int goldBefore = raid.Carry.LootGold, itemsBefore = raid.Carry.LootItems.TotalCount;
                input.PressInteract();
                yield return new WaitForSecondsRealtime(0.4f);
                Log($"After F: gold {goldBefore} -> {raid.Carry.LootGold}, loot items {itemsBefore} -> {raid.Carry.LootItems.TotalCount}.");
                yield return Shot($"{_prefix}-{index++:00}-{name}-taken");
            }
            Time.timeScale = 1f;
            File.WriteAllText(Path.Combine(_dir, $"{_prefix}-tour-log.txt"), _log.ToString());
            yield return new WaitForSecondsRealtime(0.5f);
            Finish();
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
            Debug.Log("[Gravelight map tour] " + line);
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
