using System;
using System.Collections;
using System.IO;
using System.Text;
using Gravelight.Enemies;
using Gravelight.Player;
using Gravelight.Raid;
using UnityEngine;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Plays a scripted step-2 raid and saves evidence screenshots: the stash screen, a chest
    /// prompt, lockpicking (straining, then opening), the open chest, extracting at the exit
    /// and the extraction summary. Bandits are removed so the run is the same every time; the
    /// fight itself is covered by <see cref="DemoFightDirector"/>. Uses a throwaway stash, so the
    /// player's saved stash is untouched. Starts only when asked: <c>--demo-raid &lt;dir&gt;</c>, or the
    /// editor menu "Gravelight > Play Raid Demo (Capture Evidence)".
    /// </summary>
    public sealed class RaidDemoDirector : MonoBehaviour
    {
        /// <summary>EditorPrefs key holding the evidence directory for a requested run.</summary>
        public const string EditorRequestKey = "Gravelight.RaidDemo.EvidenceDir";
        /// <summary>EditorPrefs key: quit the editor when the demo ends.</summary>
        public const string EditorExitKey = "Gravelight.RaidDemo.ExitEditor";

        private readonly StringBuilder _log = new StringBuilder();
        private string _dir;
        private bool _exitEditor;
        private FighterController _fighter;
        private RaidSession _raid;
        private ScriptedFighterInput _input;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string dir = Arg("--demo-raid");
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
            var director = new GameObject(nameof(RaidDemoDirector)).AddComponent<RaidDemoDirector>();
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
            if (_fighter == null || _raid == null)
            {
                Debug.LogError("[Gravelight] Raid demo: no FighterController/RaidSession in the scene. Rebuild it with Gravelight > Build Step 1 Greybox.");
                Finish();
                yield break;
            }

            Directory.CreateDirectory(_dir);
            Log($"Raid demo started {DateTime.Now:yyyy-MM-dd HH:mm:ss}, Unity {Application.unityVersion}");

            yield return new WaitForSecondsRealtime(1.0f);
            yield return Shot("step2-01-stash");

            _input = new ScriptedFighterInput();
            _fighter.SetInput(_input);
            if (!_raid.BeginEphemeralRaid())
            {
                Log("FAILED: could not start the raid from the starter stash.");
                Finish();
                yield break;
            }
            foreach (BanditAI bandit in FindObjectsByType<BanditAI>(FindObjectsSortMode.None)) Destroy(bandit.gameObject);
            Log($"Raid started. Carrying {_raid.Carry.Gear.Count("lockpick")} lockpicks, bandits removed for the demo.");
            yield return null;

            // Walk round the pillars to the first chest.
            LockedChest chest = _raid.Chests[0];
            yield return WalkTo(new Vector3(0f, 0f, 0f));
            yield return WalkTo(new Vector3(-8.5f, 0f, 0f));
            yield return WalkTo(chest.transform.position + chest.transform.forward * 1.5f);
            yield return LookAt(chest.InteractPoint, 1f);
            Log($"At the chest: target {(_raid.Target != null ? _raid.Target.name : "none")}");
            yield return Shot("step2-02-chest-prompt");

            _input.PressInteract();
            yield return null;
            yield return null;
            if (!_raid.Minigame.IsActive)
            {
                Log("FAILED: the lockpick screen did not open.");
                Finish();
                yield break;
            }

            var picks = new ScriptedLockpickInput();
            _raid.Minigame.SetInput(picks);
            var model = _raid.Minigame.Model;
            float near = model.SweetSpotAngle + (model.SweetSpotAngle < 90f ? 25f : -25f);
            picks.TargetAngle = near;
            yield return WaitRealtimeWhile(() => Mathf.Abs(model.PickAngle - near) > 0.5f, 3f);
            picks.TensionHeld = true;
            yield return WaitRealtimeWhile(() => !model.IsStraining, 2f);
            yield return new WaitForSeconds(0.25f);
            Log($"Straining: pick {model.PickAngle:0}°, sweet spot {model.SweetSpotAngle:0}°, turn {model.Turn:0.00}, pick wear {1f - model.PickHealth:0.00}, straining {model.IsStraining}");
            yield return Shot("step2-03-lockpick-straining");
            picks.TensionHeld = false;
            yield return new WaitForSeconds(0.4f);

            picks.TargetAngle = model.SweetSpotAngle;
            yield return WaitRealtimeWhile(() => Mathf.Abs(model.PickAngle - model.SweetSpotAngle) > 0.5f, 3f);
            picks.TensionHeld = true;
            yield return WaitRealtimeWhile(() => _raid.Minigame.IsActive, 4f);
            picks.TensionHeld = false;
            Log($"Chest open: {chest.IsOpen}. Gold {chest.Gold}, treasure '{chest.ItemId}'. Carrying {_raid.Carry.LootGold} gold, {_raid.Carry.Gear.Count("lockpick")} lockpicks.");
            yield return new WaitForSeconds(0.5f);
            yield return Shot("step2-04-chest-open");

            // Walk to the exit and hold F.
            yield return WalkTo(new Vector3(-8.5f, 0f, 9.4f));
            yield return WalkTo(_raid.Exit.transform.position + _raid.Exit.transform.forward * 2.2f);
            yield return LookAt(_raid.Exit.InteractPoint, 0.8f);
            _input.InteractHeld = true;
            yield return new WaitForSeconds(1.4f);
            Log($"Extracting: progress {_raid.ExtractProgress:0.00}");
            yield return Shot("step2-05-extracting");
            yield return WaitRealtimeWhile(() => _raid.CurrentPhase == RaidSession.Phase.Raid, 6f);
            _input.InteractHeld = false;
            yield return new WaitForSecondsRealtime(0.5f);
            var s = _raid.LastSummary;
            Log($"Raid over: extracted {s.Extracted}, banked {s.Gold} gold, {s.LootItems} treasure, {s.GearItems} gear returned. Stash now {_raid.Stash.Gold} gold, {_raid.Stash.Items.Count("lockpick")} lockpicks.");
            yield return Shot("step2-06-extracted");

            File.WriteAllText(Path.Combine(_dir, "step2-raid-demo-log.txt"), _log.ToString());
            Debug.Log("[Gravelight] Raid demo finished.\n" + _log);
            yield return new WaitForSecondsRealtime(0.5f);
            Finish();
        }

        private IEnumerator WalkTo(Vector3 point)
        {
            float t = 0f;
            _input.SprintHeld = true;
            while (t < 8f)
            {
                Vector3 to = point - _fighter.transform.position;
                to.y = 0f;
                if (to.magnitude < 0.25f) break;
                _fighter.SetViewAngles(Quaternion.LookRotation(to).eulerAngles.y, 10f);
                _input.Move = to.magnitude < 1f ? new Vector2(0f, 0.5f) : Vector2.up;
                t += Time.deltaTime;
                yield return null;
            }
            _input.Move = Vector2.zero;
            _input.SprintHeld = false;
        }

        private IEnumerator LookAt(Vector3 point, float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                Vector3 to = point - _fighter.Eyes.position;
                float yaw = Quaternion.LookRotation(new Vector3(to.x, 0f, to.z)).eulerAngles.y;
                float pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
                _fighter.SetViewAngles(yaw, pitch);
                t += Time.deltaTime;
                yield return null;
            }
        }

        private static IEnumerator WaitRealtimeWhile(Func<bool> condition, float timeout)
        {
            float start = Time.realtimeSinceStartup;
            while (condition() && Time.realtimeSinceStartup - start < timeout) yield return null;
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
            Debug.Log("[Gravelight raid demo] " + line);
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
