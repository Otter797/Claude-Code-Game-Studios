using System;
using System.Collections;
using System.IO;
using System.Text;
using Gravelight.Player;
using Gravelight.Raid;
using UnityEngine;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Build step 6 evidence: stands the player at fixed views around the manor with time paused
    /// (torches, fog and enemies frozen in place) and saves a screenshot of each.
    /// Starts only when asked: <c>--look-tour &lt;dir&gt;</c>, or "Gravelight > Play Look Tour (Capture Evidence)".
    /// </summary>
    public sealed class LookTourDirector : MonoBehaviour
    {
        /// <summary>EditorPrefs key holding the evidence directory for a requested run.</summary>
        public const string EditorRequestKey = "Gravelight.LookTour.EvidenceDir";
        /// <summary>EditorPrefs key: quit the editor when the tour ends.</summary>
        public const string EditorExitKey = "Gravelight.LookTour.ExitEditor";

        private static readonly (string name, Vector3 at, float yaw, float pitch)[] Views =
        {
            ("step6-01-gatehouse", new Vector3(0f, 0f, -40f), 0f, -4f),
            ("step6-02-great-hall", new Vector3(-9f, 0f, -28f), 25f, -6f),
            ("step6-03-portrait-gallery", new Vector3(14f, 0f, -22f), 90f, -2f),
            ("step6-04-library", new Vector3(14f, 0f, -15f), 60f, -2f),
            ("step6-05-crypt", new Vector3(-29f, 0f, -12f), 45f, -4f),
            ("step6-06-chapel", new Vector3(0f, 0f, -4.5f), 0f, -2f),
            ("step6-07-treasury", new Vector3(14f, 0f, 0f), 45f, -4f),
            ("step6-08-servants-wing", new Vector3(-14f, 0f, -24f), -80f, -4f),
            ("step6-09-hound-model", new Vector3(1.0f, 0f, -36.2f), 17f, 18f),
            ("step6-10-safe-model", new Vector3(-28.8f, 0f, -16.5f), -90f, 22f),
            ("step7-07-postern-door", new Vector3(16.5f, 0f, -6.5f), -20f, 4f),
        };

        private readonly StringBuilder _log = new StringBuilder();
        private string _dir;
        private bool _exitEditor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string dir = Arg("--look-tour");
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
            var director = new GameObject(nameof(LookTourDirector)).AddComponent<LookTourDirector>();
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
            var fighter = FindFirstObjectByType<FighterController>();
            var raid = FindFirstObjectByType<RaidSession>();
            if (fighter == null || raid == null)
            {
                Debug.LogError("[Gravelight] Look tour: open AshfordManorGreybox first.");
                Finish();
                yield break;
            }
            Directory.CreateDirectory(_dir);
            Log($"Look tour started {DateTime.Now:yyyy-MM-dd HH:mm:ss}, Unity {Application.unityVersion}");
            var input = new ScriptedFighterInput();
            fighter.SetInput(input);
            raid.BeginEphemeralRaid();
            fighter.SetInput(input);
            // Nobody reacts while the views are taken (vanishing would tint the screen).
            foreach (Enemies.BanditAI b in FindObjectsByType<Enemies.BanditAI>(FindObjectsSortMode.None)) b.enabled = false;
            yield return new WaitForSeconds(1f);

            foreach (var view in Views)
            {
                var cc = fighter.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                fighter.transform.position = view.at;
                if (cc != null) cc.enabled = true;
                fighter.SetViewAngles(view.yaw, view.pitch);
                Time.timeScale = 1f;
                // Let the volumetric fog and exposure settle at the new spot, then freeze.
                yield return new WaitForSecondsRealtime(1.2f);
                Time.timeScale = 0f;
                yield return new WaitForSecondsRealtime(0.2f);
                yield return Shot(view.name);
            }
            Time.timeScale = 1f;
            File.WriteAllText(Path.Combine(_dir, "step6-look-tour-log.txt"), _log.ToString());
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
            Debug.Log("[Gravelight look tour] " + line);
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
