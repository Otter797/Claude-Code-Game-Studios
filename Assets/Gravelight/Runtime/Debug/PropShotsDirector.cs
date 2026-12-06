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

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Evidence for the prop models: stands the player in front of each (chest, torch, door,
    /// portcullis, winch, alchemy table, skulls, barrels, lantern, armed enemies) and saves a
    /// screenshot, then opens a chest to show its lid clip. Starts only when asked:
    /// <c>--prop-shots &lt;dir&gt;</c>, or "Gravelight > Play Prop Shots (Capture Evidence)".
    /// </summary>
    public sealed class PropShotsDirector : MonoBehaviour
    {
        /// <summary>EditorPrefs key holding the evidence directory for a requested run.</summary>
        public const string EditorRequestKey = "Gravelight.PropShots.EvidenceDir";
        /// <summary>EditorPrefs key: quit the editor when done.</summary>
        public const string EditorExitKey = "Gravelight.PropShots.ExitEditor";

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

            LockedChest chest = chests.OrderBy(c => c.name).Skip(1).First();   // one in a lit room
            yield return View("props-01-chest", chest.transform, chest.transform.forward * 2.0f + chest.transform.right * 0.6f, 0.35f);
            GameObject torch = GameObject.Find("Torch_Great Hall_0");
            if (torch != null) yield return View("props-02-wall-torch", torch.transform, torch.transform.forward * 1.8f + torch.transform.right * 0.8f + Vector3.down * 0.9f, 0.3f);
            LockedDoor door = raid.Doors.FirstOrDefault();
            if (door != null) yield return View("props-03-postern-door", door.transform, new Vector3(1.2f, 0f, -3.2f), 1.3f);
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
            if (crate != null) yield return View("props-09-crate", crate.transform, crate.transform.forward * 1.6f + crate.transform.right * 0.8f, 0.2f);
            GameObject lantern = GameObject.Find("Lantern0");
            if (lantern != null) yield return View("props-10-exit-lantern", lantern.transform, lantern.transform.forward * 1.4f + Vector3.right * 0.9f, 0.3f);
            BanditAI skeleton = enemies.FirstOrDefault(b => b.Config != null && b.Config.Kind == EnemyKind.Skeleton);
            if (skeleton != null) yield return View("props-11-skeleton-sword-shield", skeleton.transform, skeleton.transform.forward * 2.6f + skeleton.transform.right * -0.9f, 1.1f);
            BanditAI bandit = enemies.FirstOrDefault(b => b.Config != null && b.Config.Kind == EnemyKind.Bandit && !b.IsAsleep);
            if (bandit != null) yield return View("props-12-bandit-sword", bandit.transform, bandit.transform.forward * 2.4f + bandit.transform.right * 0.9f, 1.2f);

            // Every loose treasure, close up with a narrow lens (the small ones are 3 cm).
            Camera cam = Camera.main;
            float fov = cam != null ? cam.fieldOfView : 60f;
            Transform[] treasures = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(t => t.name.StartsWith("Treasure_")).OrderBy(t => t.name).ToArray();
            Log($"Loose treasure spots: {treasures.Length}.");
            int n = 16;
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
                // The first of eight directions with a clear line from the eyes to the item.
                Vector3 away = t.forward * 1.1f;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 o = Quaternion.Euler(0f, k * 45f + 20f, 0f) * (t.forward * 1.1f);
                    Vector3 eye = new Vector3(t.position.x + o.x, 1.6f, t.position.z + o.z);
                    Vector3 toItem = b.center - eye;
                    if (!Physics.Raycast(eye, toItem.normalized, toItem.magnitude - 0.15f, ~0, QueryTriggerInteraction.Ignore)
                        && !Physics.CheckSphere(new Vector3(eye.x, 0.9f, eye.z), 0.3f, ~0, QueryTriggerInteraction.Ignore))
                    { away = o; break; }
                }
                yield return View($"props-{n++}-treasure-{id.Replace('_', '-')}", t, away, b.center.y - t.position.y);
            }
            if (cam != null) cam.fieldOfView = fov;

            // The chest's own opening clip.
            Time.timeScale = 1f;
            LookFrom(chest.transform.position + chest.transform.forward * 2.0f + chest.transform.right * 0.6f, chest.transform.position + Vector3.up * 0.35f);
            chest.SetContents(40, null);
            chest.Open(raid.Carry);
            yield return new WaitForSeconds(3.9f);
            Log($"Chest opened: {chest.IsOpen}.");
            yield return Shot("props-13-chest-open");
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

        private IEnumerator Loot(RaidSession raid, LootKind kind, string name, float distance, float lookHeight)
        {
            LootInteractable loot = raid.LootSpots.FirstOrDefault(l => l != null && l.Kind == kind);
            if (loot == null) yield break;
            yield return View(name, loot.transform, loot.transform.forward * distance + loot.transform.right * 0.5f, lookHeight);
        }

        private IEnumerator View(string name, Transform target, Vector3 offset, float lookHeight)
        {
            Time.timeScale = 1f;
            LookFrom(target.position + offset, target.position + Vector3.up * lookHeight);
            yield return new WaitForSecondsRealtime(1.0f);
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(0.15f);
            Log($"{name}: {target.name} at {target.position}");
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
            Vector3 eyes = _fighter.transform.position + Vector3.up * 1.6f;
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
