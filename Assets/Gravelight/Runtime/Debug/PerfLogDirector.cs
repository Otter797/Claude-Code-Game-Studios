using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Gravelight.Config;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Raid;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Frame-time benchmark: starts a raid, stands in each room for a few seconds looking around,
    /// and writes per-room frame times (average, 95th percentile, worst) to perf-log.txt.
    /// Meant for a player build: <c>Gravelight.exe --perf-log &lt;dir&gt;</c>. Enemies stay passive so
    /// every run measures the same scene. <c>--perf-map &lt;scene&gt;</c> goes to another map first;
    /// <c>--perf-without &lt;name&gt;,&lt;name&gt;</c> leaves out the parts of the map with these names, to see what they cost.
    /// </summary>
    public sealed class PerfLogDirector : MonoBehaviour
    {
        private const float WarmUpSeconds = 3f;
        private const float SecondsPerRoom = 4f;

        private string _dir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string dir = Arg("--perf-log");
            if (string.IsNullOrEmpty(dir)) return;
            var director = new GameObject(nameof(PerfLogDirector)).AddComponent<PerfLogDirector>();
            director._dir = dir;
            DontDestroyOnLoad(director.gameObject);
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
            string map = Arg("--perf-map");
            if (!string.IsNullOrEmpty(map) && SceneManager.GetActiveScene().name != map)
            {
                SceneManager.LoadScene(map);
                yield return null;
                yield return null;
            }
            var raid = FindFirstObjectByType<RaidSession>();
            var fighter = FindFirstObjectByType<FighterController>();
            var nav = FindFirstObjectByType<ManorNavigator>();
            var sb = new StringBuilder();
            sb.AppendLine($"Gravelight perf log {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"Unity {Application.unityVersion}, {SystemInfo.graphicsDeviceName}, {SystemInfo.processorType}");
            sb.AppendLine($"Map {SceneManager.GetActiveScene().name}");
            sb.AppendLine($"Screen {Screen.width}x{Screen.height}, quality '{QualitySettings.names[QualitySettings.GetQualityLevel()]}', vSync {QualitySettings.vSyncCount}");
            if (raid == null || fighter == null)
            {
                sb.AppendLine("No manor in this scene.");
                Write(sb);
                Application.Quit();
                yield break;
            }

            string without = Arg("--perf-without");
            if (!string.IsNullOrEmpty(without))
            {
                sb.AppendLine($"Without {without}");
                string[] names = without.Split(',');
                foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                    if (Array.IndexOf(names, t.name) >= 0) t.gameObject.SetActive(false);
            }

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            fighter.SetInput(new ScriptedFighterInput());
            raid.UseEphemeralStash();
            raid.BeginEphemeralRaid(Core.PlayerClass.Fighter);
            fighter.SetInput(new ScriptedFighterInput());
            foreach (Enemies.BanditAI b in FindObjectsByType<Enemies.BanditAI>(FindObjectsSortMode.None)) b.enabled = false;
            yield return new WaitForSecondsRealtime(WarmUpSeconds);

            var all = new List<float>();
            sb.AppendLine();
            sb.AppendLine("Room                 avg ms   p95 ms   worst ms   avg fps");
            ManorConfig layout = nav != null ? nav.Layout : null;
            ManorRoom[] rooms = layout != null ? layout.Rooms : new ManorRoom[0];
            foreach (ManorRoom room in rooms)
            {
                var cc = fighter.GetComponent<CharacterController>();
                cc.enabled = false;
                fighter.transform.position = new Vector3(room.Center.x, 0f, room.Center.y);
                cc.enabled = true;
                var frames = new List<float>();
                float start = Time.realtimeSinceStartup;
                float yaw = 0f;
                while (Time.realtimeSinceStartup - start < SecondsPerRoom)
                {
                    yaw += 90f * Time.unscaledDeltaTime;   // look all the way round the room
                    fighter.SetViewAngles(yaw, 0f);
                    yield return null;
                    frames.Add(Time.unscaledDeltaTime * 1000f);
                }
                frames.RemoveAt(0);   // the teleport frame
                all.AddRange(frames);
                sb.AppendLine(Row(room.Name, frames));
            }
            sb.AppendLine(Row("ALL ROOMS", all));
            Write(sb);
            Application.Quit();
        }

        private static string Row(string name, List<float> ms)
        {
            if (ms.Count == 0) return name.PadRight(20) + "  no frames";
            var sorted = ms.OrderBy(x => x).ToList();
            float avg = ms.Average();
            float p95 = sorted[Mathf.Clamp(Mathf.CeilToInt(sorted.Count * 0.95f) - 1, 0, sorted.Count - 1)];
            return $"{name,-20} {avg,7:0.00}  {p95,7:0.00}  {sorted[sorted.Count - 1],9:0.00}  {1000f / avg,8:0}";
        }

        private void Write(StringBuilder sb)
        {
            try
            {
                Directory.CreateDirectory(_dir);
                File.WriteAllText(Path.Combine(_dir, "perf-log.txt"), sb.ToString());
            }
            catch (Exception e)
            {
                Debug.LogError("[Gravelight] Could not write the perf log: " + e.Message);
            }
            Debug.Log(sb.ToString());
        }
    }
}
