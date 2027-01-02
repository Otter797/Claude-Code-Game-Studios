using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Raid;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Plays a whole raid on foot and saves evidence screenshots: the stash screen, every chest and locked door there is a way to,
    /// lockpicking (straining, then opening), the open chest, extracting at the nearest open exit and the extraction summary. It
    /// finds its way as the enemies do (<see cref="WalkMap"/>), so it also shows that a map as it is furnished can be played from
    /// start to end: whatever it cannot do it reports as FAILED, and the game ends with 1 then. Enemies are removed; the fight itself
    /// is covered by <see cref="DemoFightDirector"/>. Uses a throwaway stash, so the player's saved stash is untouched. Starts only
    /// when asked: <c>--demo-raid &lt;dir&gt;</c>, with <c>--demo-raid-map &lt;scene&gt;</c> on another map, or by the editor menu
    /// "Gravelight > Play Raid Demo (Capture Evidence)".
    /// </summary>
    public sealed class RaidDemoDirector : MonoBehaviour
    {
        /// <summary>EditorPrefs key holding the evidence directory for a requested run.</summary>
        public const string EditorRequestKey = "Gravelight.RaidDemo.EvidenceDir";
        /// <summary>EditorPrefs key: quit the editor when the demo ends.</summary>
        public const string EditorExitKey = "Gravelight.RaidDemo.ExitEditor";

        // Where it stops before a chest or a door, metres, and how long it may stand still on its way before it has got stuck, seconds.
        private const float Before = 1.4f, Stuck = 2f;
        // The game's own lockpicks do not last for all the locks, and no lock may stop this.
        private const int Lockpicks = 30;

        private readonly StringBuilder _log = new StringBuilder();
        private readonly List<(float x, float z)> _turns = new List<(float x, float z)>();
        private string _dir;
        private bool _exitEditor, _failed, _arrived, _opened;
        private float _walked;
        private int _shots;
        private FighterController _fighter;
        private RaidSession _raid;
        private ManorNavigator _navigator;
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
            string map = Arg("--demo-raid-map");
            if (!string.IsNullOrEmpty(map) && SceneManager.GetActiveScene().name != map)
            {
                SceneManager.LoadScene(map);
                yield return null;
                yield return null;
            }
            _fighter = FindFirstObjectByType<FighterController>();
            _raid = FindFirstObjectByType<RaidSession>();
            _navigator = FindFirstObjectByType<ManorNavigator>();
            Directory.CreateDirectory(_dir);
            Log($"Raid demo started {DateTime.Now:yyyy-MM-dd HH:mm:ss}, Unity {Application.unityVersion}, map {SceneManager.GetActiveScene().name}");
            if (_fighter == null || _raid == null || _navigator == null)
            {
                Fail("no player, raid or navigator in this scene");
                Finish();
                yield break;
            }

            yield return new WaitForSecondsRealtime(1.0f);
            yield return Shot("stash");

            _input = new ScriptedFighterInput();
            _fighter.SetInput(_input);
            if (!_raid.BeginEphemeralRaid(PlayerClass.Fighter))
            {
                Fail("could not start the raid from the starter stash");
                Finish();
                yield break;
            }
            foreach (BanditAI enemy in FindObjectsByType<BanditAI>(FindObjectsSortMode.None)) Destroy(enemy.gameObject);
            _raid.TakesAllAtOnce = true;
            _raid.Carry.Gear.Add("lockpick", Lockpicks);
            yield return WaitRealtimeWhile(() => _navigator.Map == null || !_navigator.Map.Done, 20f);

            // To whatever is locked and nearest on foot, again and again: behind a door there may be more.
            var tried = new HashSet<Component>();
            int chests = 0, doors = 0;
            float began = Time.time;
            while (Nearest(Locked().Where(l => !tried.Contains(l.thing)), out (Component thing, Vector3 point) next))
            {
                tried.Add(next.thing);
                bool isChest = next.thing is LockedChest;
                yield return WalkTo(next.thing, next.point);
                if (!_arrived) continue;
                yield return OpenLock(next.thing, first: isChest && chests == 0);
                if (!_opened) continue;
                if (isChest) chests++;
                else doors++;
                // An opened door takes a while to swing out of the way, and the floor behind it to be felt out.
                Transform door = next.thing.transform;
                if (!isChest) yield return WaitRealtimeWhile(() => !_navigator.Map.Done || !Way(door.position + door.forward * Before) || !Way(door.position - door.forward * Before), 6f);
            }
            int left = Locked().Count(l => l.thing is LockedChest);
            Log($"{chests} chests and {doors} doors opened in {Time.time - began:0} s, {_walked:0} m on foot; {left} chests left. Carrying {_raid.Carry.LootGold} gold.");
            if (chests == 0) Fail("not one chest was opened");

            if (!Nearest(_raid.Exits.Where(e => e != null && e.IsOpen).Select(e => ((Component)e, e.InteractPoint)), out (Component thing, Vector3 point) exit)) Fail("there is no way to an open exit");
            else
            {
                yield return WalkTo(exit.thing, exit.point);
                yield return LookAt(exit.point, 0.8f);
                if (_raid.Target != exit.thing) Fail($"at the exit '{((ExitPoint)exit.thing).DisplayName}' the player is offered {Named(_raid.Target)}");
                _input.InteractHeld = true;
                yield return new WaitForSeconds(1.4f);
                Log($"Extracting: progress {_raid.ExtractProgress:0.00}");
                yield return Shot("extracting");
                yield return WaitRealtimeWhile(() => _raid.CurrentPhase == RaidSession.Phase.Raid, 6f);
                _input.InteractHeld = false;
                yield return new WaitForSecondsRealtime(0.5f);
                if (_raid.CurrentPhase == RaidSession.Phase.Raid) Fail("the exit did not let the player out");
                else
                {
                    var s = _raid.LastSummary;
                    Log($"Raid over: extracted {s.Extracted}, banked {s.Gold} gold, {s.LootItems} treasure, {s.GearItems} gear returned. Stash now {_raid.Stash.Gold} gold.");
                    if (!s.Extracted) Fail("the raid did not end with an extraction");
                    yield return Shot("extracted");
                }
            }

            Log(_failed ? "The raid could NOT be played through." : "The raid was played through.");
            File.WriteAllText(Path.Combine(_dir, "raid-demo-log.txt"), _log.ToString());
            yield return new WaitForSecondsRealtime(0.5f);
            Finish();
        }

        // Everything that is still locked in this raid, and where the player reaches for it.
        private IEnumerable<(Component thing, Vector3 point)> Locked() =>
            _raid.Chests.Where(c => c != null && c.gameObject.activeInHierarchy && !c.IsOpen).Select(c => ((Component)c, c.InteractPoint))
                .Concat(_raid.Doors.Where(d => d != null && !d.IsOpen).Select(d => ((Component)d, d.InteractPoint)));

        // The one with the shortest way there; false when there is a way to none.
        private bool Nearest(IEnumerable<(Component thing, Vector3 point)> things, out (Component thing, Vector3 point) nearest)
        {
            nearest = default;
            float shortest = float.MaxValue;
            foreach ((Component thing, Vector3 point) in things)
            {
                if (!Way(Stand(thing, point))) continue;
                float length = 0f;
                Vector3 at = _fighter.transform.position;
                foreach ((float x, float z) in _turns)
                {
                    length += new Vector2(x - at.x, z - at.z).magnitude;
                    at = new Vector3(x, 0f, z);
                }
                if (length >= shortest) continue;
                shortest = length;
                nearest = (thing, point);
            }
            return nearest.thing != null;
        }

        // Where one stands before a thing: a good step from it, on whichever side of it one can get to, or as near to it as there is room.
        private Vector3 Stand(Component thing, Vector3 point)
        {
            foreach (Vector3 side in new[] { thing.transform.forward, -thing.transform.forward })
            {
                Vector3 spot = thing.transform.position + side * Before;
                WalkGrid grid = _navigator.Map.Grid;
                if (grid.IsFree(grid.ColumnOf(spot.x), grid.RowOf(spot.z)) && !Physics.Linecast(spot + Vector3.up * 1.6f, point + side * 0.4f, ~0, QueryTriggerInteraction.Ignore) && Way(spot)) return spot;
            }
            return point;
        }

        // Finds the whole way to a place, whatever its length; false when there is none.
        private bool Way(Vector3 to)
        {
            Vector3 from = _fighter.transform.position;
            return _navigator.Map.Grid.Find(from.x, from.z, to.x, to.z, _turns, int.MaxValue);
        }

        // Walks there from turning to turning; what the walls and the furniture do to it on the way is up to the game.
        private IEnumerator WalkTo(Component thing, Vector3 point)
        {
            Vector3 spot = Stand(thing, point);
            _arrived = Way(spot);
            Vector3 set = _fighter.transform.position;
            float still = 0f, went = 0f;
            foreach ((float x, float z) in _turns.ToArray())
            {
                while (_arrived)
                {
                    Vector3 at = _fighter.transform.position;
                    var to = new Vector3(x - at.x, 0f, z - at.z);
                    if (to.magnitude < 0.2f) break;
                    _fighter.SetViewAngles(Quaternion.LookRotation(to).eulerAngles.y, 5f);
                    _input.Move = to.magnitude < 0.6f ? new Vector2(0f, 0.5f) : Vector2.up;
                    yield return null;
                    Vector3 step = _fighter.transform.position - at;
                    float gone = new Vector2(step.x, step.z).magnitude;
                    went += gone;
                    still = gone < 0.3f * Time.deltaTime ? still + Time.deltaTime : 0f;
                    if (still > Stuck) _arrived = false;
                }
            }
            _input.Move = Vector2.zero;
            _walked += went;
            Vector3 end = _fighter.transform.position;
            if (_arrived) Log($"Walked {went:0.0} m to {Named(thing)}");
            else Fail($"got stuck at ({end.x:0.00}, {end.z:0.00}) in {_navigator.RoomName(end) ?? "no room"} on the way from ({set.x:0.0}, {set.z:0.0}) to {Named(thing)}");
        }

        // Picks a lock as a good thief does; at the first one it shows how it strains when the pick is off the sweet spot.
        private IEnumerator OpenLock(Component thing, bool first)
        {
            _opened = false;
            yield return LookAt(thing is LockedChest c ? c.InteractPoint : ((LockedDoor)thing).InteractPoint, first ? 1f : 0.4f);
            if (_raid.Target != thing)
            {
                Fail($"before {Named(thing)} the player is offered {Named(_raid.Target)}");
                yield break;
            }
            if (first) yield return Shot("chest-prompt");
            _input.PressInteract();
            yield return null;
            yield return null;
            if (!_raid.Minigame.IsActive)
            {
                Fail($"the lockpick screen did not open at {Named(thing)}");
                yield break;
            }

            var picks = new ScriptedLockpickInput();
            _raid.Minigame.SetInput(picks);
            var model = _raid.Minigame.Model;
            if (first)
            {
                float near = model.SweetSpotAngle + (model.SweetSpotAngle < 90f ? 25f : -25f);
                picks.TargetAngle = near;
                yield return WaitRealtimeWhile(() => Mathf.Abs(model.PickAngle - near) > 0.5f, 3f);
                picks.TensionHeld = true;
                yield return WaitRealtimeWhile(() => !model.IsStraining, 2f);
                yield return new WaitForSeconds(0.25f);
                Log($"Straining: pick {model.PickAngle:0}°, sweet spot {model.SweetSpotAngle:0}°, turn {model.Turn:0.00}, pick wear {1f - model.PickHealth:0.00}, straining {model.IsStraining}");
                yield return Shot("lockpick-straining");
                picks.TensionHeld = false;
                yield return new WaitForSeconds(0.4f);
            }
            picks.TargetAngle = model.SweetSpotAngle;
            yield return WaitRealtimeWhile(() => Mathf.Abs(model.PickAngle - model.SweetSpotAngle) > 0.5f, 3f);
            picks.TensionHeld = true;
            yield return WaitRealtimeWhile(() => _raid.Minigame.IsActive, 4f);
            picks.TensionHeld = false;
            _opened = thing is LockedChest chest ? chest.IsOpen : ((LockedDoor)thing).IsOpen;
            if (!_opened) Fail($"{Named(thing)} did not open");
            else if (thing is LockedChest open) Log($"Chest open: {open.Gold} gold, treasure '{open.ItemId}'. Carrying {_raid.Carry.LootGold} gold, {_raid.Carry.Gear.Count("lockpick")} lockpicks.");
            if (!first) yield break;
            yield return new WaitForSeconds(4f);   // the lid takes nearly that long
            yield return Shot("chest-open");
        }

        // What a thing is and where, for the log.
        private string Named(Component thing)
        {
            if (thing == null) return "nothing";
            Vector3 at = thing.transform.position;
            string name = thing is LockedDoor door ? door.DisplayName : thing is ExitPoint exit ? exit.DisplayName : thing.name;
            return $"'{name}' at ({at.x:0.0}, {at.z:0.0}) in {_navigator.RoomName(at) ?? "no room"}";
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
            name = $"raid-{++_shots:00}-{name}.png";
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, name));
            Log($"Screenshot {name}");
            for (int i = 0; i < 3; i++) yield return null;
        }

        private void Log(string line)
        {
            _log.AppendLine(line);
            Debug.Log("[Gravelight raid demo] " + line);
        }

        private void Fail(string what)
        {
            _failed = true;
            Log("FAILED: " + what + ".");
        }

        private void Finish()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            if (_exitEditor) UnityEditor.EditorApplication.Exit(_failed ? 1 : 0);
            else UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit(_failed ? 1 : 0);
#endif
        }
    }
}
