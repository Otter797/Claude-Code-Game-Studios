using System;
using System.Collections;
using System.IO;
using System.Text;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Plays a scripted step-1 fight and saves evidence screenshots, so a session
    /// without a human at the mouse can show the fight. It starts only when asked:
    /// the player was launched with <c>--demo-fight &lt;absolute dir&gt;</c>, or the editor
    /// menu "Gravelight > Play Demo Fight (Capture Evidence)" set the request.
    /// Shots: three bandits approaching, block raised, combo swing, bandit down,
    /// Overwhelmed with a 4th bandit, and the death screen. Writes a log next to them.
    /// </summary>
    public sealed class DemoFightDirector : MonoBehaviour
    {
        /// <summary>EditorPrefs key holding the evidence directory for a requested run.</summary>
        public const string EditorRequestKey = "Gravelight.DemoFight.EvidenceDir";
        /// <summary>EditorPrefs key: quit the editor when the demo ends.</summary>
        public const string EditorExitKey = "Gravelight.DemoFight.ExitEditor";

        private readonly StringBuilder _log = new StringBuilder();
        private string _dir;
        private FighterController _fighter;
        private Step1Session _session;
        private ScriptedFighterInput _input;
        private bool _exitEditor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string dir = Arg("--demo-fight");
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
            var go = new GameObject(nameof(DemoFightDirector));
            var director = go.AddComponent<DemoFightDirector>();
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
            _session = FindFirstObjectByType<Step1Session>();
            if (_fighter == null || _session == null)
            {
                Debug.LogError("[Gravelight] Demo fight: no FighterController/Step1Session in the scene. Open Step1Greybox first.");
                yield break;
            }

            Directory.CreateDirectory(_dir);
            _input = new ScriptedFighterInput();
            _fighter.SetInput(_input);
            Log($"Demo fight started {DateTime.Now:yyyy-MM-dd HH:mm:ss}, Unity {Application.unityVersion}");

            yield return null;
            // With the step-2 raid layer the scene opens on the stash screen: start a throwaway raid.
            var raid = FindFirstObjectByType<Gravelight.Raid.RaidSession>();
            if (raid != null && raid.CurrentPhase == Gravelight.Raid.RaidSession.Phase.Stash)
            {
                raid.BeginEphemeralRaid();
                _fighter.SetInput(_input);
                Log("Started a throwaway raid (the saved stash is untouched).");
            }
            yield return Wait(1.0f);
            // The bandits start just outside their detection radius: walk in until one notices.
            _input.Move = Vector2.up;
            yield return WaitUntil(AnyAware, 6f);
            _input.Move = Vector2.zero;
            yield return Wait(1.2f);
            yield return Shot("step1-01-three-bandits");

            yield return WaitUntil(AnyWindingUp, 8f);
            _input.BlockHeld = true;
            yield return Wait(0.3f);
            yield return Shot("step1-02-block-raised");
            yield return Wait(0.9f);
            _input.BlockHeld = false;
            LogState("after first block");

            for (int k = 0; k < 3; k++)
            {
                _input.PressAttack();
                yield return Wait(0.3f);
                if (k == 1) yield return Shot("step1-03-combo-swing");
                yield return Wait(0.35f);
            }
            LogState("after opening combo");

            yield return Fight(() => DeadBandits() >= 1, 15f);
            yield return Wait(0.6f);
            yield return Shot("step1-04-bandit-down");
            LogState("first bandit down");

            int threshold = _fighter.Overwhelmed.Threshold;
            float idleStart = _fighter.Stamina.Current;
            yield return Wait(1.0f);
            Log($"Regen check (not Overwhelmed, engaged {_fighter.EngagedCount}): stamina {idleStart:0.0} -> {_fighter.Stamina.Current:0.0} over 1 s");

            int spawned = 0;
            while (LiveBandits() < threshold && spawned < 4)
            {
                _session.SpawnExtraBandit();
                spawned++;
            }
            Log($"Spawned {spawned} extra bandit(s) to reach {threshold} live bandits");
            yield return WaitUntil(() => _fighter.IsOverwhelmed, 10f);
            LogState(_fighter.IsOverwhelmed ? "Overwhelmed reached" : "Overwhelmed NOT reached in 10 s");
            yield return Shot("step1-05-overwhelmed");

            float owStart = _fighter.Stamina.Current;
            yield return Wait(1.5f);
            Log($"Regen check (Overwhelmed={_fighter.IsOverwhelmed}, engaged {_fighter.EngagedCount}): stamina {owStart:0.0} -> {_fighter.Stamina.Current:0.0} over 1.5 s (expected no rise)");

            _input.BlockHeld = true;
            yield return WaitUntil(() => _fighter.IsDead, 30f);
            _input.BlockHeld = false;
            yield return Wait(1.8f);
            yield return Shot(_fighter.IsDead ? "step1-06-death" : "step1-06-end");
            LogState("end");

            File.WriteAllText(Path.Combine(_dir, "step1-demo-fight-log.txt"), _log.ToString());
            Debug.Log("[Gravelight] Demo fight finished.\n" + _log);
            yield return Wait(0.5f);
            Finish();
        }

        private IEnumerator Fight(Func<bool> until, float timeout)
        {
            float t = 0f;
            while (t < timeout && !until() && !_fighter.IsDead)
            {
                FaceNearest();
                BanditAI threat = NearestWindingUp(3.2f);
                if (threat != null && _fighter.Stamina.Current > 20f)
                {
                    _input.BlockHeld = true;
                }
                else
                {
                    _input.BlockHeld = false;
                    BanditAI nearest = Nearest();
                    if (nearest != null && Distance(nearest) <= 2.6f) _input.PressAttack();
                    _input.Move = nearest != null && Distance(nearest) > 2.2f ? Vector2.up : Vector2.zero;
                }
                t += Time.deltaTime;
                yield return null;
            }
            _input.BlockHeld = false;
            _input.Move = Vector2.zero;
        }

        private IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                FaceNearest();
                t += Time.deltaTime;
                yield return null;
            }
        }

        private IEnumerator WaitUntil(Func<bool> condition, float timeout)
        {
            float t = 0f;
            while (t < timeout && !condition())
            {
                FaceNearest();
                t += Time.deltaTime;
                yield return null;
            }
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(_dir, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Log($"Screenshot {name}.png");
            for (int i = 0; i < 3; i++) yield return null;
        }

        private void FaceNearest()
        {
            if (_fighter == null || _fighter.IsDead) return;
            BanditAI target = Nearest();
            if (target == null) return;
            Vector3 to = target.transform.position - _fighter.transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f) return;
            float wanted = Quaternion.LookRotation(to).eulerAngles.y;
            float yaw = Mathf.MoveTowardsAngle(_fighter.Yaw, wanted, 360f * Time.deltaTime);
            _fighter.SetViewAngles(yaw, 8f);
        }

        private BanditAI Nearest()
        {
            BanditAI best = null;
            float bestDist = float.MaxValue;
            foreach (var b in FindObjectsByType<BanditAI>(FindObjectsSortMode.None))
            {
                if (b.IsDead) continue;
                float d = Distance(b);
                if (d < bestDist) { bestDist = d; best = b; }
            }
            return best;
        }

        private BanditAI NearestWindingUp(float range)
        {
            foreach (var b in FindObjectsByType<BanditAI>(FindObjectsSortMode.None))
                if (!b.IsDead && b.IsWindingUp && Distance(b) <= range) return b;
            return null;
        }

        private bool AnyWindingUp() => NearestWindingUp(4f) != null;

        private bool AnyAware()
        {
            foreach (var b in FindObjectsByType<BanditAI>(FindObjectsSortMode.None))
                if (!b.IsDead && b.IsAware) return true;
            return false;
        }

        private float Distance(BanditAI b)
        {
            Vector3 d = b.transform.position - _fighter.transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        private int DeadBandits()
        {
            int n = 0;
            foreach (var b in FindObjectsByType<BanditAI>(FindObjectsSortMode.None)) if (b.IsDead) n++;
            return n;
        }

        private int LiveBandits()
        {
            int n = 0;
            foreach (var b in FindObjectsByType<BanditAI>(FindObjectsSortMode.None)) if (!b.IsDead) n++;
            return n;
        }

        private void LogState(string label)
        {
            Log($"[{Time.timeSinceLevelLoad:0.0}s] {label}: health {_fighter.Health.Current:0}/{_fighter.Health.Max:0}, " +
                $"stamina {_fighter.Stamina.Current:0}/{_fighter.Stamina.Max:0}, engaged {_fighter.EngagedCount}, " +
                $"overwhelmed {_fighter.IsOverwhelmed}, live bandits {LiveBandits()}, dead {DeadBandits()}");
        }

        private void Log(string line)
        {
            _log.AppendLine(line);
            Debug.Log("[Gravelight demo] " + line);
        }

        private void Finish()
        {
#if UNITY_EDITOR
            if (_exitEditor) UnityEditor.EditorApplication.Exit(0);
            else UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
