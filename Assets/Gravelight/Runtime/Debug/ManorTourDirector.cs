using System;
using System.Collections;
using System.IO;
using System.Text;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Raid;
using UnityEngine;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Scripted tour of the greybox manor that saves evidence screenshots and a log:
    /// a top-down overview, the gatehouse start, a bandit following the player through a
    /// door, a bandit losing the player and walking home, an open exit and a barred exit.
    /// Uses a throwaway stash. Starts only when asked: <c>--manor-tour &lt;dir&gt;</c>, or the
    /// editor menu "Gravelight > Play Manor Tour (Capture Evidence)".
    /// </summary>
    public sealed class ManorTourDirector : MonoBehaviour
    {
        /// <summary>EditorPrefs key holding the evidence directory for a requested run.</summary>
        public const string EditorRequestKey = "Gravelight.ManorTour.EvidenceDir";
        /// <summary>EditorPrefs key: quit the editor when the tour ends.</summary>
        public const string EditorExitKey = "Gravelight.ManorTour.ExitEditor";

        private readonly StringBuilder _log = new StringBuilder();
        private string _dir;
        private bool _exitEditor;
        private FighterController _fighter;
        private RaidSession _raid;
        private ManorNavigator _nav;
        private ScriptedFighterInput _input;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string dir = Arg("--manor-tour");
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
            var director = new GameObject(nameof(ManorTourDirector)).AddComponent<ManorTourDirector>();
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
            _fighter = FindFirstObjectByType<FighterController>();
            _raid = FindFirstObjectByType<RaidSession>();
            _nav = FindFirstObjectByType<ManorNavigator>();
            if (_fighter == null || _raid == null || _nav == null)
            {
                Debug.LogError("[Gravelight] Manor tour: open AshfordManorGreybox (Gravelight > Build Greybox Manor) first.");
                Finish();
                yield break;
            }

            Directory.CreateDirectory(_dir);
            Log($"Manor tour started {DateTime.Now:yyyy-MM-dd HH:mm:ss}, Unity {Application.unityVersion}");
            _input = new ScriptedFighterInput();
            _fighter.SetInput(_input);
            _raid.BeginEphemeralRaid();
            _fighter.SetInput(_input);
            var open = new StringBuilder();
            foreach (ExitPoint e in _raid.Exits) open.Append(e.DisplayName).Append(e.IsOpen ? " (open), " : " (barred), ");
            Log($"Raid started. Exits: {open}rooms {_nav.Graph.Rooms.Count}, doors {_nav.Graph.Doors.Count}, unlinked doors {_nav.Graph.UnlinkedDoors.Count}.");
            yield return new WaitForSeconds(0.5f);

            // 1. Overview from above.
            var overviewGo = new GameObject("OverviewCamera");
            var overview = overviewGo.AddComponent<Camera>();
            overview.depth = 50f;
            overview.fieldOfView = 60f;
            overview.farClipPlane = 300f;
            overviewGo.transform.SetPositionAndRotation(new Vector3(0f, 78f, -14f), Quaternion.Euler(90f, 0f, 0f));
            yield return new WaitForSeconds(0.4f);
            yield return Shot("step2-manor-01-overview");
            Destroy(overviewGo);
            yield return null;

            // 2. The gatehouse, where the raid starts.
            BanditAI gateBandit = NearestBandit(new Vector3(2f, 0f, -33f));
            yield return new WaitForSeconds(0.3f);
            yield return Shot("step2-manor-02-gatehouse");

            // 3. Keep only the gatehouse bandit; it follows the player into the Great Hall.
            foreach (BanditAI b in FindObjectsByType<BanditAI>(FindObjectsSortMode.None))
                if (b != gateBandit) Destroy(b.gameObject);
            yield return null;
            Teleport(new Vector3(0f, 0f, -15f), 180f);
            gateBandit.Alert();
            float t0 = Time.time;
            yield return WaitWhile(() => _nav.RoomName(gateBandit.transform.position) != "Great Hall", 12f);
            float through = Time.time - t0;
            Log($"Chase: alerted bandit in {_nav.RoomName(gateBandit.Home)}; reached the Great Hall after {through:0.0} s " +
                $"(room now {_nav.RoomName(gateBandit.transform.position)}, state {gateBandit.CurrentState}).");
            yield return new WaitForSeconds(0.6f);
            yield return Shot("step2-manor-03-bandit-through-door");

            // 4. The player slips away to the Treasury; the bandit loses them and walks home.
            Teleport(new Vector3(20f, 0f, 10f), 0f);
            float lost = -1f;
            t0 = Time.time;
            while (Time.time - t0 < 30f)
            {
                if (lost < 0f && gateBandit.CurrentState == BanditAI.State.ReturnHome) lost = Time.time - t0;
                if (lost >= 0f && gateBandit.CurrentState == BanditAI.State.Idle) break;
                yield return null;
            }
            float home = (gateBandit.transform.position - gateBandit.Home).magnitude;
            Log($"Lose interest: gave up after {(lost < 0f ? "never" : lost.ToString("0.0") + " s")}; " +
                $"after {Time.time - t0:0.0} s state {gateBandit.CurrentState}, room {_nav.RoomName(gateBandit.transform.position)}, {home:0.0} m from its post.");

            // 5. An open exit and a barred one.
            ExitPoint openExit = null, barred = null;
            foreach (ExitPoint e in _raid.Exits)
            {
                if (e.IsOpen && openExit == null) openExit = e;
                if (!e.IsOpen && barred == null) barred = e;
            }
            if (openExit != null)
            {
                FaceExit(openExit);
                yield return new WaitForSeconds(0.5f);
                Log($"Open exit {openExit.DisplayName}: target {(_raid.Target != null ? _raid.Target.name : "none")}");
                yield return Shot("step2-manor-04-open-exit");
            }
            if (barred != null)
            {
                FaceExit(barred);
                yield return new WaitForSeconds(0.5f);
                Log($"Barred exit {barred.DisplayName}: target {(_raid.Target != null ? _raid.Target.name : "none")}");
                yield return Shot("step2-manor-05-barred-exit");
            }

            File.WriteAllText(Path.Combine(_dir, "step2-manor-tour-log.txt"), _log.ToString());
            Debug.Log("[Gravelight] Manor tour finished.\n" + _log);
            yield return new WaitForSecondsRealtime(0.5f);
            Finish();
        }

        private void FaceExit(ExitPoint exit)
        {
            Vector3 inward = exit.transform.forward;
            Vector3 stand = exit.transform.position + inward * 1.5f;
            Vector3 look = -inward;
            Teleport(stand, Quaternion.LookRotation(look).eulerAngles.y);
            _fighter.SetViewAngles(_fighter.Yaw, 8f);
        }

        private void Teleport(Vector3 position, float yaw)
        {
            var cc = _fighter.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            _fighter.transform.position = position;
            if (cc != null) cc.enabled = true;
            _fighter.SetViewAngles(yaw, 5f);
        }

        private static BanditAI NearestBandit(Vector3 point)
        {
            BanditAI best = null;
            float bestSqr = float.MaxValue;
            foreach (BanditAI b in FindObjectsByType<BanditAI>(FindObjectsSortMode.None))
            {
                float sqr = (b.transform.position - point).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = b;
                }
            }
            return best;
        }

        private static IEnumerator WaitWhile(Func<bool> condition, float timeout)
        {
            float start = Time.time;
            while (condition() && Time.time - start < timeout) yield return null;
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, name + ".png"));
            Log($"Screenshot {name}.png");
            for (int i = 0; i < 3; i++) yield return null;
        }

        private void Log(string line)
        {
            _log.AppendLine(line);
            Debug.Log("[Gravelight manor tour] " + line);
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
