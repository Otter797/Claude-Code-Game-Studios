using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Gravelight.Combat;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using Gravelight.Raid;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Pictures of all that the screen tells during a raid, and of the three pages a raid can end with: got out, killed, given up. It
    /// goes through one short raid for each, from a throwaway stash. Starts only when asked: <c>--raid-screen-shots &lt;dir&gt;</c>.
    /// </summary>
    public sealed class RaidScreenShotsDirector : MonoBehaviour
    {
        private readonly StringBuilder _log = new StringBuilder();
        private readonly ScriptedFighterInput _hands = new ScriptedFighterInput();
        private string _dir;
        private RaidSession _raid;
        private FighterController _player;
        private BanditAI[] _enemies;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "--raid-screen-shots");
            if (at < 0 || at + 1 >= args.Length) return;
            var director = new GameObject(nameof(RaidScreenShotsDirector)).AddComponent<RaidScreenShotsDirector>();
            director._dir = args[at + 1];
            DontDestroyOnLoad(director.gameObject);
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(_dir);
            yield return null;

            // In at the gate, to a lock, and out again with what was found.
            yield return Begin(PlayerClass.Fighter, first: true);
            yield return new WaitForSeconds(1f);
            yield return Shot("raid-01-just-in");
            LockedChest chest = _raid.Chests.First(c => c != null && c.gameObject.activeInHierarchy && !c.IsOpen);
            StandBefore(chest.transform, chest.InteractPoint);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("raid-02-a-lock");
            Find(125, ("gold_candlestick", 1), ("ancient_coin", 3), ("silver_goblet", 1));
            _raid.Carry.Gear.TryRemove("lockpick");
            Fell(3);
            ExitPoint exit = _raid.Exits.First(e => e != null && e.IsOpen);
            StandBefore(exit.transform, exit.InteractPoint);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("raid-03-a-way-out");
            _hands.InteractHeld = true;
            yield return new WaitForSeconds(1.2f);
            yield return Shot("raid-04-getting-out");
            for (float t = 0f; _raid.CurrentPhase == RaidSession.Phase.Raid && t < 6f; t += Time.unscaledDeltaTime) yield return null;
            _hands.InteractHeld = false;
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot("end-01-got-out");

            // An archer with few arrows left, in trouble, and dead.
            yield return Begin(PlayerClass.Ranger, first: false);
            Find(48, ("bronze_bell", 1));
            int arrows = _raid.Carry.Gear.Count("arrows");
            if (arrows > 7) _raid.Carry.Gear.TryRemove("arrows", arrows - 7);
            LootBarrel barrel = _raid.Barrels.FirstOrDefault(b => b != null && !b.IsSearched);
            if (barrel != null)
            {
                StandBefore(barrel.transform, barrel.InteractPoint);
                yield return new WaitForSeconds(3f);
                barrel.SetContents(14);
                _raid.TrySearchBarrel(barrel);
                yield return new WaitForSeconds(0.3f);
                yield return Shot("raid-05-a-message");
            }
            var crowd = new object[] { new object(), new object(), new object(), new object() };
            foreach (object one in crowd) _player.Engagement.Tracker.Engage(one);
            BanditAI killer = _enemies.FirstOrDefault(e => e.Config != null && e.Config.DisplayName.Length > 0);
            Vector3 me = _player.transform.position;
            _player.Suffer(_player.Health.Current * 0.78f, null);
            _player.ReceiveHit(new Hit(1f, me - _player.transform.right * 4f, killer != null ? killer.gameObject : null));
            yield return new WaitForSeconds(0.25f);
            yield return Shot("raid-06-too-many");
            foreach (object one in crowd) _player.Engagement.Tracker.Disengage(one);
            _raid.TollBells();
            yield return new WaitForSeconds(1.2f);
            yield return Shot("raid-07-bells");
            _player.ReceiveHit(new Hit(10000f, me + _player.transform.forward * 2f, killer != null ? killer.gameObject : null));
            yield return new WaitForSecondsRealtime(2.6f);
            yield return Shot("end-02-died");

            // A wizard under a ward, held fast, who gives up.
            yield return Begin(PlayerClass.Wizard, first: false);
            var caster = _player.GetComponent<Skills.SkillCaster>();
            yield return new WaitForSeconds(3f);
            if (caster.Mana != null) caster.Mana.TrySpend(caster.Mana.Max * 0.45f);
            foreach (Skills.PlayerSkill skill in caster.Slots) if (skill != null) skill.Cooldown?.Start();
            _player.Suffer(_player.Health.Current * 0.35f, null);
            _player.Ward.Raise(30f, 20f);
            yield return new WaitForSeconds(1.5f);
            yield return Shot("raid-08-a-wizard");
            _player.TryGrab(this, 8f, 0.5f, 6);
            for (int i = 0; i < 2; i++) _player.Grab?.Struggle();
            yield return new WaitForSeconds(0.3f);
            yield return Shot("raid-09-held-fast");
            _player.ReleaseGrab(this);
            _raid.AbandonRaid();
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot("end-03-gave-up");

            File.WriteAllText(Path.Combine(_dir, "raid-screen-shots-log.txt"), _log.ToString());
            Application.Quit();
        }

        // A new raid in this map, with the enemies standing still.
        private IEnumerator Begin(PlayerClass who, bool first)
        {
            if (!first) yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().name);
            yield return null;
            Time.timeScale = 1f;
            _raid = FindFirstObjectByType<RaidSession>();
            _player = FindFirstObjectByType<FighterController>();
            _raid.BeginEphemeralRaid(who);
            _player.SetInput(_hands);
            _enemies = BanditAI.Living.ToArray();
            foreach (BanditAI enemy in _enemies) enemy.enabled = false;         // from now on they are not among the living
            Log($"A raid as {who}: ways out {string.Join(", ", _raid.Exits.Where(e => e != null && e.IsOpen).Select(e => e.DisplayName))}.");
        }

        private void Find(int gold, params (string id, int count)[] things)
        {
            _raid.Carry.AddLootGold(gold);
            foreach ((string id, int count) in things) _raid.Carry.LootItems.Add(id, count);
        }

        private void Fell(int count)
        {
            foreach (BanditAI enemy in _enemies.Take(count)) enemy.ReceiveHit(new Hit(100000f, _player.transform.position, _player.gameObject));
            Log($"Felled {_raid.Felled}.");
        }

        private void StandBefore(Transform thing, Vector3 look)
        {
            const float before = 1.7f;
            var body = _player.GetComponent<CharacterController>();
            body.enabled = false;
            _player.transform.position = thing.position + thing.forward * before;
            body.enabled = true;
            Vector3 to = look - _player.Eyes.position;
            _player.SetViewAngles(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, name + ".png"));
            Log($"{name}: {_raid.RaidDisplay.Words().Replace("\n", " | ")}");
            yield return new WaitForSecondsRealtime(0.2f);
        }

        private void Log(string line)
        {
            _log.AppendLine(line);
            Debug.Log("[Gravelight raid screen] " + line);
        }
    }
}
