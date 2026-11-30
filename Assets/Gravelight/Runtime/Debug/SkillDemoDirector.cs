using System;
using System.Collections;
using System.IO;
using System.Text;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using Gravelight.Raid;
using Gravelight.Skills;
using UnityEngine;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Scripted step-3 demo in the step-1 arena, with screenshots and a log: picking the rogue on
    /// the stash screen, Vanish in front of three bandits and the reveal on attack, then the
    /// wizard's staff, mana and Blink. Uses a throwaway stash. Starts only when asked:
    /// <c>--skill-demo &lt;dir&gt;</c>, or the editor menu "Gravelight > Play Class Skills Demo".
    /// </summary>
    public sealed class SkillDemoDirector : MonoBehaviour
    {
        /// <summary>EditorPrefs key holding the evidence directory for a requested run.</summary>
        public const string EditorRequestKey = "Gravelight.SkillDemo.EvidenceDir";
        /// <summary>EditorPrefs key: quit the editor when the demo ends.</summary>
        public const string EditorExitKey = "Gravelight.SkillDemo.ExitEditor";

        private readonly StringBuilder _log = new StringBuilder();
        private string _dir;
        private bool _exitEditor;
        private FighterController _fighter;
        private RaidSession _raid;
        private SkillCaster _caster;
        private ScriptedFighterInput _input;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string dir = Arg("--skill-demo");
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
            var director = new GameObject(nameof(SkillDemoDirector)).AddComponent<SkillDemoDirector>();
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
            _caster = _fighter != null ? _fighter.GetComponent<SkillCaster>() : null;
            if (_fighter == null || _raid == null || _caster == null || _caster.Roster == null)
            {
                Debug.LogError("[Gravelight] Skill demo: rebuild the scene with Gravelight > Build Step 1 Greybox first.");
                Finish();
                yield break;
            }

            Directory.CreateDirectory(_dir);
            Log($"Class skills demo started {DateTime.Now:yyyy-MM-dd HH:mm:ss}, Unity {Application.unityVersion}");

            // 1. The stash screen with the rogue chosen.
            yield return new WaitForSecondsRealtime(0.8f);
            _raid.SelectClass(PlayerClass.Rogue);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot("step3-01-stash-rogue");

            // 2. Rogue raid: let the bandits engage.
            _input = new ScriptedFighterInput();
            _raid.BeginEphemeralRaid(PlayerClass.Rogue);
            _fighter.SetInput(_input);
            Log($"Raid as {_caster.CurrentClass.DisplayName}: weapon {_fighter.Sword.Weapon.name}, slot Q {_caster.Slots[0]?.DisplayName}, slot E {(_caster.Slots[1] != null ? _caster.Slots[1].DisplayName : "empty")}");
            _input.Move = Vector2.up;
            yield return WaitUntil(() => _fighter.EngagedCount >= 2, 8f);
            _input.Move = Vector2.zero;
            yield return Wait(0.6f);
            Log($"Engaged before Vanish: {_fighter.EngagedCount}");
            yield return Shot("step3-02-rogue-engaged");

            // 3. Vanish.
            _input.PressSkill(0);
            yield return Wait(1.5f);
            Log($"After Vanish 1.5 s: hidden {_fighter.IsHidden}, engaged {_fighter.EngagedCount}, bandits {BanditStates()}");
            yield return Shot("step3-03-vanished");
            yield return Wait(4f);
            Log($"After Vanish 5.5 s: hidden {_fighter.IsHidden}, engaged {_fighter.EngagedCount}, health {_fighter.Health.Current:0}, bandits {BanditStates()}");

            // 4. Attack reveals.
            _input.PressAttack();
            yield return Wait(0.4f);
            var vanish = _caster.Find<VanishSkill>();
            Log($"After attacking: hidden {_fighter.IsHidden}, Vanish cooldown {vanish.Cooldown.Remaining:0.0} s of {vanish.Cooldown.Duration:0} s");
            yield return Shot("step3-04-revealed");

            // 5. Wizard: staff, mana, Blink.
            foreach (BanditAI b in FindObjectsByType<BanditAI>(FindObjectsSortMode.None)) Destroy(b.gameObject);
            _caster.ApplyClass(_caster.Roster.Find(PlayerClass.Wizard));
            Teleport(new Vector3(0f, 0f, -9f), 0f);
            yield return Wait(0.6f);
            Log($"Wizard: weapon {_fighter.Sword.Weapon.name}, mana {_caster.Mana.Current:0}/{_caster.Mana.Max:0}, slot Q {_caster.Slots[0]?.DisplayName}");
            yield return Shot("step3-05-wizard-before-blink");

            Vector3 before = _fighter.transform.position;
            _input.PressSkill(0);
            yield return null;
            yield return null;
            Vector3 after = _fighter.transform.position;
            Log($"Blink 1 (clear path): {before.z:0.00} -> {after.z:0.00} ({(after - before).magnitude:0.00} m), mana {_caster.Mana.Current:0}");
            yield return Shot("step3-06-wizard-after-blink");

            // Toward the north wall: the blink stops short of it.
            yield return Wait(_caster.Slots[0].Cooldown.Remaining + 0.2f);
            Teleport(new Vector3(0f, 0f, 7f), 0f);
            yield return null;
            before = _fighter.transform.position;
            _input.PressSkill(0);
            yield return null;
            yield return null;
            after = _fighter.transform.position;
            Log($"Blink 2 (toward the wall at z 12): {before.z:0.00} -> {after.z:0.00}; body edge at {after.z + 0.35f:0.00}");

            File.WriteAllText(Path.Combine(_dir, "step3-skill-demo-log.txt"), _log.ToString());
            Debug.Log("[Gravelight] Class skills demo finished.\n" + _log);
            yield return new WaitForSecondsRealtime(0.5f);
            Finish();
        }

        private string BanditStates()
        {
            var sb = new StringBuilder();
            foreach (BanditAI b in FindObjectsByType<BanditAI>(FindObjectsSortMode.None))
                sb.Append(b.CurrentState).Append(b.CanSeeTarget ? "(sees)" : "(blind)").Append(' ');
            return sb.ToString();
        }

        private void Teleport(Vector3 position, float yaw)
        {
            var cc = _fighter.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            _fighter.transform.position = position;
            if (cc != null) cc.enabled = true;
            _fighter.SetViewAngles(yaw, 5f);
        }

        private IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        private static IEnumerator WaitUntil(Func<bool> condition, float timeout)
        {
            float t = 0f;
            while (!condition() && t < timeout)
            {
                t += Time.deltaTime;
                yield return null;
            }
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
            Debug.Log("[Gravelight skill demo] " + line);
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
