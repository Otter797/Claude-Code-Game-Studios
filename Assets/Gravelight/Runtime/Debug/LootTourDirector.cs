using System;
using System.Collections;
using System.IO;
using System.Text;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Loot;
using Gravelight.Player;
using Gravelight.Raid;
using Gravelight.Skills;
using UnityEngine;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Scripted tour of the step-4 loot interactions in the greybox manor, with screenshots and a log.
    /// It switches class for each interaction, stands in front of it, opens the minigame, takes a shot
    /// and solves it through the minigame's own rules. Uses a throwaway stash. Starts only when asked:
    /// <c>--loot-tour &lt;dir&gt;</c>, or the editor menu "Gravelight > Play Loot Tour (Capture Evidence)".
    /// </summary>
    public sealed class LootTourDirector : MonoBehaviour
    {
        /// <summary>EditorPrefs key holding the evidence directory for a requested run.</summary>
        public const string EditorRequestKey = "Gravelight.LootTour.EvidenceDir";
        /// <summary>EditorPrefs key: quit the editor when the tour ends.</summary>
        public const string EditorExitKey = "Gravelight.LootTour.ExitEditor";

        // What the loot spots take.
        internal static readonly string[] LootTools = { "disarm_kit", "pry_bar", "reagents", "ritual_candles", "holy_water" };

        private readonly StringBuilder _log = new StringBuilder();
        private string _dir;
        private bool _exitEditor;
        private FighterController _fighter;
        private RaidSession _raid;
        private SkillCaster _caster;
        private ScriptedMinigameInput _mini;
        private ScriptedFighterInput _input;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string dir = Arg("--loot-tour");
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
            var director = new GameObject(nameof(LootTourDirector)).AddComponent<LootTourDirector>();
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
            if (_fighter == null || _raid == null || _caster == null || _raid.LootSpots.Count == 0)
            {
                Debug.LogError("[Gravelight] Loot tour: rebuild the manor (Gravelight > Build Greybox Manor) first.");
                Finish();
                yield break;
            }
            Directory.CreateDirectory(_dir);
            Log($"Loot tour started {DateTime.Now:yyyy-MM-dd HH:mm:ss}, Unity {Application.unityVersion}");

            _input = new ScriptedFighterInput();
            _raid.BeginEphemeralRaid(PlayerClass.Rogue);
            _raid.TakesAllAtOnce = true;
            _fighter.SetInput(_input);
            yield return null;
            _mini = new ScriptedMinigameInput();
            _raid.LootHost.SetInput(_mini);
            // Calm, sturdy run: the tour is about the loot, not the fighting.
            foreach (BanditAI b in new System.Collections.Generic.List<BanditAI>(BanditAI.Living))
                if (!b.IsAsleep) b.gameObject.SetActive(false);
            foreach (string tool in LootTools) _raid.Carry.Gear.Add(tool, 3);
            yield return new WaitForSeconds(0.5f);

            // 1. Rogue: the strongbox glint and prompt, then the dial.
            yield return Visit(LootKind.Safe, PlayerClass.Rogue, "step4-01-strongbox-prompt");
            yield return OpenShot("step4-02-strongbox-dial", 1.2f);
            yield return SolveSafe();
            yield return new WaitForSeconds(0.4f);
            yield return Shot("step4-02c-strongbox-opened");   // the box stays put, its lid lifts (playtest 2026-12-04)

            // 2. The wrong class: a rogue at the fighter's puzzle box (no glint, a refusal).
            yield return Visit(LootKind.PuzzleBox, PlayerClass.Rogue, "step4-02b-wrong-class");
            Log($"Rogue tries the puzzle box: opened {_raid.TryStartLoot(FirstOf(LootKind.PuzzleBox))}");

            // 3. Rogue: pickpocket the sleeping servant (from behind).
            yield return VisitPickpocket();

            // 4. Ranger: trapped coffer.
            yield return Visit(LootKind.TrappedChest, PlayerClass.Ranger, null);
            yield return Open();
            var trap = (WireTrapGame)_raid.LootHost.Game;
            for (int w = 0; w < trap.Model.Wires; w++)
            {
                _mini.PressNumber(w + 1);
                yield return null;
                _mini.PressPrimary();
                yield return WaitWhile(() => !trap.Model.IsProbed(w), 3f);
                if (trap.Model.IsSlack(w)) break;
            }
            yield return Shot("step4-03-trapped-coffer");
            _mini.PressNumber(trap.Model.Slack + 1);
            yield return null;
            _mini.PressAlternate();
            yield return WaitClosed();
            Log($"Trapped coffer: {Outcome(LootKind.TrappedChest)}");

            // 5. Ranger: the portrait's latch.
            yield return Visit(LootKind.HiddenMechanism, PlayerClass.Ranger, null, "Portrait");
            yield return Open();
            var latch = (LatchGame)_raid.LootHost.Game;
            var hidden = new Vector2(latch.Model.LatchAcross, latch.Model.LatchUp);
            foreach (float off in new[] { 0.55f, 0.3f, 0.09f })
            {
                int before = latch.Model.Presses;
                _mini.Pointer = latch.WayTo(Vector2.MoveTowards(hidden, latch.Middle, off));
                yield return null;
                _mini.PressPrimary();
                yield return WaitWhile(() => latch.Model.Presses == before || latch.Model.Pressing, 3f);
            }
            yield return Shot("step4-04-portrait-latch");
            _mini.Pointer = latch.WayTo(hidden);
            yield return null;
            _mini.PressPrimary();
            yield return WaitClosed();
            Log($"Portrait: {Outcome(LootKind.HiddenMechanism)}");

            // 6. Wizard: read the clue, then the alchemist's seal.
            LootInteractable seal = FirstOf(LootKind.AlchemistSeal);
            Log("Alchemist's clue: " + seal.Clue.Read());
            yield return Visit(LootKind.AlchemistSeal, PlayerClass.Wizard, null);
            yield return Open();
            var sealGame = (SequenceGame)_raid.LootHost.Game;
            for (int i = 0; i < sealGame.Model.Length; i++)
            {
                int poured = i;
                yield return WaitWhile(() => !sealGame.Ready, 4f);
                _mini.PressNumber(sealGame.Model.Answer[i] + 1);
                yield return WaitWhile(() => sealGame.Model.Entered.Count == poured && sealGame.State == PuzzleState.Working, 4f);
                if (i == 0) yield return Shot("step4-05-alchemist-seal");
            }
            yield return WaitClosed();
            Log($"Alchemist's seal: {Outcome(LootKind.AlchemistSeal)}");

            // 7. Fighter: the puzzle box.
            yield return Visit(LootKind.PuzzleBox, PlayerClass.Fighter, "step4-06-puzzle-box-prompt");
            yield return OpenShot("step4-07-puzzle-box", 1.5f);
            _raid.LootHost.Close();
            yield return null;

            // 8. Fighter: the winch raises the portcullis.
            yield return Visit(LootKind.Winch, PlayerClass.Fighter, null);
            yield return Open();
            var winch = (WinchGame)_raid.LootHost.Game;
            int cranks = 0;
            float t0 = Time.time;
            while (_raid.LootHost.IsActive && Time.time - t0 < 40f)
            {
                if (winch.Ready && winch.State == PuzzleState.Working && winch.Model.Bar.InWindow)
                {
                    _mini.PressPrimary();
                    cranks++;
                    if (cranks == 3) { yield return null; yield return Shot("step4-08-winch"); }
                }
                yield return null;
            }
            Log($"Winch: portcullis open {FirstOf(LootKind.Winch).Portcullis.IsOpen}");
            yield return new WaitForSeconds(2.2f);
            Teleport(new Vector3(20f, 0f, -5.5f), 0f);
            yield return new WaitForSeconds(0.4f);
            yield return Shot("step4-09-portcullis-open");

            // 9. Anyone: the warded rune vault (with the legendary relic).
            yield return Visit(LootKind.RuneVault, PlayerClass.Rogue, null);
            yield return Open();
            // A step that did not open (the vault's unlock price, say) is logged and skipped, so the tour still ends.
            if (_raid.LootHost.IsActive && _raid.LootHost.Game is RuneVaultGame vault)
            {
                yield return new WaitForSeconds(vault.Model.ShowSeconds * 2.6f);
                yield return Shot("step4-10-rune-vault");
                t0 = Time.time;
                bool touched = false;
                while (_raid.LootHost.IsActive && Time.time - t0 < 60f)
                {
                    RuneMemoryModel ward = vault.Model;
                    if (ward.Showing || ward.State != PuzzleState.Working) { yield return null; continue; }
                    int entered = ward.Entered, round = ward.Round, rune = ward.Sequence[entered];
                    _mini.Pointer = vault.WayTo(rune);
                    yield return new WaitForSeconds(0.25f);
                    _mini.PressPrimary();
                    _mini.PressNumber(rune + 1);   // where it is played in words
                    float clicked = Time.time;
                    yield return new WaitWhile(() => ward.Entered == entered && ward.Round == round && ward.State == PuzzleState.Working && Time.time - clicked < 1.5f);
                    if (touched) continue;
                    touched = true;
                    yield return Shot("step4-10b-rune-touched");
                }
                Log($"Rune vault: {Outcome(LootKind.RuneVault)}; legendary relics left {_raid.Carry.Gear.Count("legendary_relic")}");
            }
            else Log("Rune vault: skipped, it did not open");

            // 10. Anyone: the cursed relic.
            yield return Visit(LootKind.CursedRelic, PlayerClass.Rogue, null);
            yield return Open();
            if (_raid.LootHost.IsActive && _raid.LootHost.Game is RelicGame relic)
            {
                float hp = _fighter.Health.Current;
                t0 = Time.time;
                bool shot = false;
                while (_raid.LootHost.IsActive && Time.time - t0 < 20f)
                {
                    if (relic.Ready) _mini.Pointer = new Vector2(-relic.Model.Mark / _raid.LootContext().Config.RelicPerPixel * 0.5f, 0f);
                    if (!shot && relic.Model.Progress > 0.4f) { yield return Shot("step4-11-cursed-relic"); shot = true; }
                    yield return null;
                }
                Log($"Cursed relic: {Outcome(LootKind.CursedRelic)}; health {hp:0} -> {_fighter.Health.Current:0}");
            }
            else Log("Cursed relic: skipped, it did not open");

            Log($"Carrying {_raid.Carry.LootGold} gold, {_raid.Carry.LootItems.TotalCount} treasures.");
            var inventory = FindFirstObjectByType<UI.InventoryScreen>();
            if (inventory != null)
            {
                // A fuller satchel for the picture: one of everything that lies loose in the manor.
                foreach (string id in new[] { "golden_idol", "pearl_necklace", "illuminated_book", "bone_dice", "bone_dice", "ancient_coin" }) _raid.Carry.LootItems.Add(id);
                foreach (string id in UI.ItemArt.Known)
                    if (id != "cursed_relic" && _raid.Carry.Gear.Count(id) == 0) _raid.Carry.Gear.Add(id);
                Log($"Inventory opened: {inventory.Open()}; worth {inventory.WorthShown} gold");
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Shot("inventory-01");
                inventory.Close();
            }
            File.WriteAllText(Path.Combine(_dir, "step4-loot-tour-log.txt"), _log.ToString());
            Debug.Log("[Gravelight] Loot tour finished.\n" + _log);
            yield return new WaitForSecondsRealtime(0.5f);
            Finish();
        }

        private IEnumerator VisitPickpocket()
        {
            LootInteractable pocket = FirstOf(LootKind.Pickpocket);
            BanditAI victim = pocket.Victim;
            SetClass(PlayerClass.Rogue);
            Vector3 behind = victim.transform.position - victim.transform.forward * 1.3f;
            Teleport(behind, Quaternion.LookRotation(victim.transform.forward).eulerAngles.y);
            yield return new WaitForSeconds(0.4f);
            _fighter.SetViewAngles(_fighter.Yaw, 20f);
            yield return null;
            Log($"Pickpocket: victim asleep {victim.IsAsleep}, offered {pocket.IsOffered(_fighter, _raid.LootContext().Config)}");
            yield return Shot("step4-12-pickpocket-prompt");
            _raid.TryStartLoot(pocket);
            yield return null;
            var game = (PickpocketGame)_raid.LootHost.Game;
            yield return WaitWhile(() => !game.Ready || !game.Bar.InWindow, 8f);
            _mini.PressPrimary();
            yield return new WaitForSeconds(0.25f);
            yield return Shot("step4-12b-purse-caught");
            yield return WaitClosed();
            Log($"Pickpocket: {Outcome(LootKind.Pickpocket)}; victim still asleep {victim.IsAsleep}");
        }

        private IEnumerator Visit(LootKind kind, PlayerClass cls, string shot, string name = null)
        {
            LootInteractable loot = FirstOf(kind, name);
            SetClass(cls);
            Vector3 front = loot.transform.forward;
            Vector3 stand = loot.transform.position + front * 1.6f;
            Teleport(stand, Quaternion.LookRotation(-front).eulerAngles.y);
            yield return new WaitForSeconds(0.3f);
            LookAt(loot.InteractPoint);
            yield return new WaitForSeconds(0.3f);
            Log($"{loot.DisplayName} as {cls}: target {(_raid.Target != null ? _raid.Target.name : "none")}");
            if (shot != null) yield return Shot(shot);
        }

        private IEnumerator Open()
        {
            Component target = _raid.Target;
            LootInteractable loot = target as LootInteractable;
            if (loot == null || !_raid.TryStartLoot(loot)) Log("FAILED to open " + (target != null ? target.name : "nothing"));
            yield return null;
        }

        private IEnumerator OpenShot(string name, float wait)
        {
            yield return Open();
            yield return new WaitForSeconds(wait);
            yield return Shot(name);
        }

        private IEnumerator SolveSafe()
        {
            var safe = (SafeGame)_raid.LootHost.Game;
            for (int n = 0; n < safe.Model.Length && _raid.LootHost.IsActive; n++)
            {
                for (int i = 0; i < safe.Model.DialSize && !safe.Model.OnTarget; i++) safe.Model.Turn(1f);
                _mini.PressPrimary();
                yield return new WaitForSeconds(0.2f);
            }
            yield return WaitClosed();
            Log($"Strongbox: {Outcome(LootKind.Safe)}");
        }

        private void SetClass(PlayerClass cls)
        {
            _raid.SelectClass(cls);
            _caster.ApplyClass(_caster.Roster.Find(cls));
            foreach (LootInteractable l in _raid.LootSpots) l.ShowGlintFor(cls);
        }

        private string Outcome(LootKind kind) => FirstOf(kind).Done
            ? $"done, carrying {_raid.Carry.LootGold} gold"
            : "not done";

        private LootInteractable FirstOf(LootKind kind, string name = null)
        {
            foreach (LootInteractable l in _raid.LootSpots)
                if (l.Kind == kind && (name == null || l.DisplayName == name)) return l;
            return null;
        }

        private void LookAt(Vector3 point)
        {
            Vector3 to = point - _fighter.Eyes.position;
            float yaw = Quaternion.LookRotation(new Vector3(to.x, 0f, to.z)).eulerAngles.y;
            float pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            _fighter.SetViewAngles(yaw, pitch);
        }

        private void Teleport(Vector3 position, float yaw)
        {
            var cc = _fighter.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            _fighter.transform.position = position;
            if (cc != null) cc.enabled = true;
            _fighter.SetViewAngles(yaw, 5f);
        }

        private IEnumerator WaitClosed() => WaitWhile(() => _raid.LootHost.IsActive, 5f);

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
            Debug.Log("[Gravelight loot tour] " + line);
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
