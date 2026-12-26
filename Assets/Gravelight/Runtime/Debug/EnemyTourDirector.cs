using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Enemies;
using Gravelight.Player;
using Gravelight.Raid;
using UnityEngine;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Scripted tour of the step-5 enemy types in the manor that saves evidence screenshots and a log:
    /// a portrait of each type, a skeleton blocking, a cultist's bolt in flight, a ghoul's grab, and a
    /// hound and a cultist sensing a vanished player. Starts only when asked: <c>--enemy-tour &lt;dir&gt;</c>,
    /// or the editor menu "Gravelight > Play Enemy Tour (Capture Evidence)".
    /// </summary>
    public sealed class EnemyTourDirector : MonoBehaviour
    {
        /// <summary>EditorPrefs key holding the evidence directory for a requested run.</summary>
        public const string EditorRequestKey = "Gravelight.EnemyTour.EvidenceDir";
        /// <summary>EditorPrefs key: quit the editor when the tour ends.</summary>
        public const string EditorExitKey = "Gravelight.EnemyTour.ExitEditor";

        private readonly StringBuilder _log = new StringBuilder();
        private string _dir;
        private bool _exitEditor;
        private FighterController _fighter;
        private RaidSession _raid;
        private ScriptedFighterInput _input;
        private readonly List<BanditAI> _all = new List<BanditAI>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string dir = Arg("--enemy-tour");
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
            var director = new GameObject(nameof(EnemyTourDirector)).AddComponent<EnemyTourDirector>();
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
                Debug.LogError("[Gravelight] Enemy tour: open AshfordManorGreybox (Gravelight > Build Greybox Manor) first.");
                Finish();
                yield break;
            }

            Directory.CreateDirectory(_dir);
            Log($"Enemy tour started {DateTime.Now:yyyy-MM-dd HH:mm:ss}, Unity {Application.unityVersion}");
            _input = new ScriptedFighterInput();
            _fighter.SetInput(_input);
            _raid.BeginEphemeralRaid();
            _fighter.SetInput(_input);
            yield return new WaitForSeconds(0.5f);

            _all.AddRange(BanditAI.Living);   // hidden enemies leave Living, so keep our own list
            var counts = new Dictionary<EnemyKind, int>();
            foreach (BanditAI b in BanditAI.Living)
            {
                EnemyKind k = b.Config != null ? b.Config.Kind : EnemyKind.Bandit;
                counts[k] = counts.TryGetValue(k, out int n) ? n + 1 : 1;
            }
            var census = new StringBuilder();
            foreach (var pair in counts) census.Append(pair.Key).Append(' ').Append(pair.Value).Append(", ");
            Log($"Manor enemies: {census}");

            // 1. A portrait of each type, frozen in time so nobody moves.
            int index = 1;
            foreach (EnemyKind kind in new[] { EnemyKind.Bandit, EnemyKind.Cultist, EnemyKind.Skeleton, EnemyKind.Ghoul, EnemyKind.Hound, EnemyKind.GraveKnight })
            {
                BanditAI e = FirstOf(kind);
                if (e == null)
                {
                    Log($"No {kind} in the manor.");
                    continue;
                }
                Time.timeScale = 0f;
                Vector3 front = e.transform.position + e.transform.forward * (kind == EnemyKind.GraveKnight ? 4.5f : 3.2f);
                LookFrom(front, e.transform.position + Vector3.up * (e.HitHeight * 0.6f));
                yield return new WaitForSecondsRealtime(0.3f);
                Log($"{e.Config.DisplayName}: health {e.Health.Max}, scale {e.transform.lossyScale.x:0.00}, room spawn {e.Home}.");
                yield return Shot($"step5-0{index++}-{kind.ToString().ToLowerInvariant()}");
            }
            Time.timeScale = 1f;

            // 2. A skeleton's shield takes a hit from the front.
            BanditAI skeleton = FirstOf(EnemyKind.Skeleton);
            if (skeleton != null)
            {
                Isolate(skeleton);
                Vector3 front = skeleton.transform.position + skeleton.transform.forward * 2f;
                LookFrom(front, skeleton.transform.position + Vector3.up * 1.1f);
                int blocks = 0, attempts = 0;
                while (blocks == 0 && attempts < 12 && !skeleton.IsDead)
                {
                    // A shield is only raised outside a swing or a stagger, so wait for one (up to 3 s).
                    float waited = 0f;
                    while (waited < 3f && !CanRaiseShield(skeleton.CurrentState))
                    {
                        waited += Time.deltaTime;
                        yield return null;
                    }
                    skeleton.transform.rotation = Quaternion.LookRotation(front - skeleton.transform.position);
                    skeleton.ReceiveHit(new Hit(20f, front, _fighter.gameObject));
                    attempts++;
                    blocks = skeleton.Blocks;
                    if (blocks == 0) yield return new WaitForSeconds(0.7f);
                }
                Log($"Skeleton: {blocks} block(s) in {attempts} front hit(s); health {skeleton.Health.Current:0}/{skeleton.Health.Max}.");
                yield return Shot("step5-07-skeleton-block");
                float before = skeleton.Health.Current;
                skeleton.ReceiveHit(new Hit(20f, skeleton.transform.position - skeleton.transform.forward * 2f, _fighter.gameObject));
                Log($"Skeleton hit from behind: took {before - skeleton.Health.Current:0}.");
            }

            // 3. A cultist's bolt in flight.
            BanditAI cultist = FirstOf(EnemyKind.Cultist);
            if (cultist != null)
            {
                Isolate(cultist);
                Vector3 stand = cultist.transform.position + cultist.transform.forward * 9f;
                Vector3 side = stand + Vector3.Cross(Vector3.up, cultist.transform.forward) * 3f;
                LookFrom(side, Vector3.Lerp(stand, cultist.transform.position, 0.5f) + Vector3.up * 1.3f);
                _fighter.transform.position = stand;
                cultist.Alert();
                float t0 = Time.time;
                EnemyBolt bolt = null;
                float healthBefore = _fighter.Health.Current;
                while (bolt == null && Time.time - t0 < 8f)
                {
                    bolt = FindFirstObjectByType<EnemyBolt>();
                    yield return null;
                }
                if (bolt != null)
                {
                    yield return new WaitForSeconds(0.25f);
                    Time.timeScale = 0f;
                    Log($"Cultist cast a bolt after {Time.time - t0:0.0} s from {Vector3.Distance(cultist.transform.position, _fighter.transform.position):0.0} m.");
                    yield return Shot("step5-08-cultist-bolt");
                    Time.timeScale = 1f;
                    yield return new WaitForSeconds(1f);
                    Log($"Player took {healthBefore - _fighter.Health.Current:0} from the bolt.");
                }
                else Log("Cultist never cast.");
            }

            // 4. A ghoul's lunge and grab.
            BanditAI ghoul = FirstOf(EnemyKind.Ghoul);
            if (ghoul != null)
            {
                Isolate(ghoul);
                Vector3 stand = ghoul.transform.position + ghoul.transform.forward * 4.5f;
                LookFrom(stand, ghoul.transform.position + Vector3.up * 1.2f);
                ghoul.Alert();
                float t0 = Time.time;
                yield return WaitWhile(() => !_fighter.IsGrabbed, 6f);
                Log(_fighter.IsGrabbed ? $"Ghoul lunged and grabbed after {Time.time - t0:0.0} s." : "Ghoul never grabbed.");
                yield return new WaitForSeconds(0.4f);
                yield return Shot("step5-09-ghoul-grab");
                int presses = 0;
                while (_fighter.IsGrabbed && presses < 10)
                {
                    _input.PressStruggle();
                    presses++;
                    yield return null;
                    yield return null;
                }
                Log($"Broke free after {presses} presses; grabbed now {_fighter.IsGrabbed}.");
            }

            // 5. Senses: a vanished player next to a hound, and next to a cultist.
            foreach (EnemyKind kind in new[] { EnemyKind.Hound, EnemyKind.Cultist, EnemyKind.Bandit })
            {
                BanditAI e = FirstOf(kind);
                if (e == null) continue;
                Isolate(e);
                LookFrom(e.transform.position + e.transform.forward * 4f, e.transform.position + Vector3.up);
                _fighter.IsHidden = true;
                yield return new WaitForSeconds(0.6f);
                Log($"Vanished player 4 m from a {e.Config.DisplayName}: sensed {e.CanSeeTarget}.");
                if (kind == EnemyKind.Hound) yield return Shot("step5-10-hound-scents-vanished");
                _fighter.IsHidden = false;
            }

            File.WriteAllText(Path.Combine(_dir, "step5-enemy-tour-log.txt"), _log.ToString());
            Debug.Log("[Gravelight] Enemy tour finished.\n" + _log);
            yield return new WaitForSecondsRealtime(0.5f);
            Finish();
        }

        private BanditAI FirstOf(EnemyKind kind)
        {
            foreach (BanditAI b in _all)
                if (b != null && !b.IsDead && b.Config != null && b.Config.Kind == kind) return b;
            return null;
        }

        // Only this enemy keeps acting; the rest are put away so the shot shows one thing.
        private static bool CanRaiseShield(BanditAI.State s) =>
            s != BanditAI.State.WindUp && s != BanditAI.State.Strike && s != BanditAI.State.Stagger
            && s != BanditAI.State.Lunge && s != BanditAI.State.Grab;

        private void Isolate(BanditAI keep)
        {
            foreach (BanditAI b in _all)
                if (b != keep && b != null) b.gameObject.SetActive(false);
            keep.gameObject.SetActive(true);
        }

        private void LookFrom(Vector3 position, Vector3 target)
        {
            var cc = _fighter.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            _fighter.transform.position = new Vector3(position.x, 0f, position.z);
            if (cc != null) cc.enabled = true;
            Physics.SyncTransforms();
            Vector3 eyes = _fighter.Eyes != null ? _fighter.Eyes.position : _fighter.transform.position + Vector3.up * 1.6f;
            Vector3 d = target - eyes;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            _fighter.SetViewAngles(yaw, pitch);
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
            yield return new WaitForSecondsRealtime(0.15f);
        }

        private void Log(string line)
        {
            _log.AppendLine(line);
            Debug.Log("[Gravelight enemy tour] " + line);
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
