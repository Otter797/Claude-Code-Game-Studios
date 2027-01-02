using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Loot;
using Gravelight.Player;
using Gravelight.Raid;
using UnityEngine;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Evidence for the Skyrim-style lock screen and the ritual skulls riddle: opens a chest's lock,
    /// screenshots it turning near the sweet spot and straining away from it, then hears the skulls.
    /// Starts only when asked: <c>--minigame-shots &lt;dir&gt;</c>, or "Gravelight > Play Minigame Shots (Capture Evidence)".
    /// </summary>
    public sealed class MinigameShotsDirector : MonoBehaviour
    {
        /// <summary>EditorPrefs key holding the evidence directory for a requested run.</summary>
        public const string EditorRequestKey = "Gravelight.MinigameShots.EvidenceDir";
        /// <summary>EditorPrefs key: quit the editor when done.</summary>
        public const string EditorExitKey = "Gravelight.MinigameShots.ExitEditor";

        private readonly StringBuilder _log = new StringBuilder();
        private string _dir;
        private bool _exitEditor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string dir = Arg("--minigame-shots");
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
            var director = new GameObject(nameof(MinigameShotsDirector)).AddComponent<MinigameShotsDirector>();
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
            var fighter = FindFirstObjectByType<FighterController>();
            if (raid == null || fighter == null)
            {
                Debug.LogError("[Gravelight] Minigame shots: open AshfordManorGreybox first.");
                Finish();
                yield break;
            }
            Directory.CreateDirectory(_dir);
            fighter.SetInput(new ScriptedFighterInput());
            raid.BeginEphemeralRaid(PlayerClass.Wizard);
            raid.TakesAllAtOnce = true;
            fighter.SetInput(new ScriptedFighterInput());
            foreach (Enemies.BanditAI b in Enemies.BanditAI.Living.ToList()) b.enabled = false;   // a quiet manor for the shots
            yield return new WaitForSeconds(0.5f);

            // The lock screen.
            LockedChest chest = FindObjectsByType<LockedChest>(FindObjectsSortMode.None).First(c => c.gameObject.activeInHierarchy);
            var minigame = FindFirstObjectByType<LockpickMinigame>();
            var picks = new ScriptedLockpickInput { Speed = 400f };
            minigame.SetInput(picks);
            Assert(raid.TryStartLockpicking(chest), "lock opened");
            yield return null;
            LockpickModel model = minigame.Model;
            Log($"Chest {chest.name}: {LockTiers.Name(chest.Tier)} lock, sweet spot {model.SweetSpotAngle:0} degrees.");

            picks.TargetAngle = model.SweetSpotAngle + (model.SweetSpotAngle > 90f ? -30f : 30f);   // well beside it, on the side that has the room
            yield return new WaitForSeconds(0.4f);
            picks.TensionHeld = true;
            float t0 = Time.time;
            while (!model.IsStraining && Time.time - t0 < 3f) yield return null;
            Log($"Off the sweet spot: turn {model.Turn:0.00}, straining {model.IsStraining}, pick health {model.PickHealth:0.00}.");
            yield return Shot("lockpick-01-straining");
            bool snapped = false;
            minigame.PickSnapped += () => snapped = true;
            t0 = Time.time;
            while (!snapped && Time.time - t0 < 6f) yield return null;
            picks.TensionHeld = false;
            Log($"Forced on: the pick snapped {snapped}, after {Time.time - t0:0.0} s.");
            yield return new WaitForSeconds(0.2f);
            yield return Shot("lockpick-03-snapped");
            yield return new WaitForSeconds(0.5f);

            picks.TargetAngle = model.SweetSpotAngle;
            yield return new WaitForSeconds(0.4f);
            picks.TensionHeld = true;
            t0 = Time.time;
            while (model.Turn < 0.6f && Time.time - t0 < 3f) yield return null;
            Log($"On the sweet spot: turn {model.Turn:0.00}.");
            yield return Shot("lockpick-02-turning");
            t0 = Time.time;
            while (minigame.IsActive && Time.time - t0 < 4f) yield return null;
            if (minigame.IsActive) minigame.Close("");
            Log($"Chest open: {chest.IsOpen}.");
            picks.TensionHeld = false;

            // The ritual skulls.
            LootInteractable skulls = raid.LootSpots.First(l => l.Kind == LootKind.RitualSkulls);
            Log($"Skulls note: {skulls.Clue.Read()}");
            var input = new ScriptedMinigameInput();
            raid.LootHost.SetInput(input);
            if (!raid.TryStartLoot(skulls))
            {
                Log("FAILED: skulls did not open");
                Finish();
                yield break;
            }
            yield return new WaitForSeconds(0.3f);
            var game = (SkullRiddleGame)raid.LootHost.Game;
            Log($"Riddle answer: skull {game.Riddle.Target + 1}.");
            t0 = Time.time;
            while (game.Whispering && Time.time - t0 < 8f) yield return null;
            input.PressNumber(game.Riddle.Target + 1);
            yield return new WaitForSeconds(0.8f);
            yield return Shot("skulls-01-riddle");
            input.PressPrimary();
            t0 = Time.time;
            while (raid.LootHost.IsActive && Time.time - t0 < 6f) yield return null;
            Log($"Skulls done: {skulls.Done}.");

            // The ranger's wolf companion next to an enemy dire hound: same model, told apart by size and colour.
            var caster = fighter.GetComponent<Skills.SkillCaster>();
            Enemies.BanditAI hound = FindObjectsByType<Enemies.BanditAI>(FindObjectsSortMode.None).FirstOrDefault(b => b.Config != null && b.Config.Kind == Config.EnemyKind.Hound);
            if (caster != null && caster.RangerSkills != null && hound != null)
            {
                var cc = fighter.GetComponent<CharacterController>();
                cc.enabled = false;
                fighter.transform.position = hound.transform.position + hound.transform.forward * 4.5f + hound.transform.right * 1f;
                cc.enabled = true;
                Skills.WolfCompanion pet = Skills.WolfCompanion.Summon(fighter, caster.RangerSkills);
                pet.enabled = false;   // hold still for the shot
                pet.transform.position = hound.transform.position + hound.transform.right * 1.8f;
                pet.transform.rotation = hound.transform.rotation;
                Vector3 look = hound.transform.position + Vector3.up * 0.6f - fighter.Eyes.position;
                fighter.SetViewAngles(Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg + 12f, -Mathf.Atan2(look.y, new Vector2(look.x, look.z).magnitude) * Mathf.Rad2Deg);
                yield return new WaitForSeconds(0.5f);
                Log("Wolf companion summoned beside the dire hound.");
                yield return Shot("wolf-companion-vs-hound");
                Destroy(pet.gameObject);
            }

            // Damage direction arcs: one hit from the left, one blocked hit from behind-right.
            Vector3 me = fighter.transform.position;
            fighter.ReceiveHit(new Combat.Hit(1f, me - fighter.transform.right * 4f, null));
            var hud = FindFirstObjectByType<UI.CombatHud>();
            if (hud != null) hud.ShowDamageFrom(me - fighter.transform.forward * 4f + fighter.transform.right * 3f, true);
            yield return new WaitForSeconds(0.2f);
            Log($"Damage arcs showing: {(hud != null ? hud.ActiveDamageIndicators : 0)}.");
            yield return Shot("hud-damage-direction");
            yield return new WaitForSeconds(1.2f);

            // Vanished: the blue tint only at the screen's edges (playtest 2026-12-04).
            fighter.IsHidden = true;
            yield return new WaitForSeconds(0.3f);
            Log("Vanished view (edge tint).");
            yield return Shot("hud-vanish-edges");
            fighter.IsHidden = false;
            yield return new WaitForSeconds(0.2f);

            // The pause menu.
            var pause = FindFirstObjectByType<UI.PauseMenu>();
            if (pause != null)
            {
                pause.Open();
                yield return new WaitForSecondsRealtime(0.3f);
                Log($"Pause menu open: {pause.IsOpen}, time scale {Time.timeScale}.");
                yield return Shot("pause-01-settings");
                pause.Close();
            }

            File.WriteAllText(Path.Combine(_dir, "minigame-shots-log.txt"), _log.ToString());
            yield return new WaitForSecondsRealtime(0.5f);
            Finish();
        }

        private void Assert(bool ok, string what)
        {
            if (!ok) Log("FAILED: " + what);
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
            Debug.Log("[Gravelight minigame shots] " + line);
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
