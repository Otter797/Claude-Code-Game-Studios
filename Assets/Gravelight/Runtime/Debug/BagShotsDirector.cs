using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Loot;
using Gravelight.Player;
using Gravelight.Raid;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Pictures of what is found in a raid and where it goes: a chest as it is looked through, the full bag, the sack on the floor, a
    /// rich hoard, the page at the end and the stash afterwards. One raid of the fighter in the map that is loaded, from a throwaway
    /// stash, with nobody about. Starts only when asked: <c>--bag-shots &lt;dir&gt;</c>.
    /// </summary>
    public sealed class BagShotsDirector : MonoBehaviour
    {
        private readonly StringBuilder _log = new StringBuilder();
        private readonly ScriptedFighterInput _hands = new ScriptedFighterInput();
        private string _dir;
        private RaidSession _raid;
        private FighterController _player;
        private InventoryScreen _page;
        private LockedChest _chest;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "--bag-shots");
            if (at < 0 || at + 1 >= args.Length) return;
            var director = new GameObject(nameof(BagShotsDirector)).AddComponent<BagShotsDirector>();
            director._dir = args[at + 1];
            DontDestroyOnLoad(director.gameObject);
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(_dir);
            yield return null;
            _raid = FindFirstObjectByType<RaidSession>();
            _player = FindFirstObjectByType<FighterController>();
            _page = _raid.GetComponent<InventoryScreen>();
            _raid.BeginEphemeralRaid(PlayerClass.Fighter);
            _player.SetInput(_hands);
            foreach (BanditAI enemy in BanditAI.Living.ToArray()) enemy.gameObject.SetActive(false);
            Random.InitState(11);
            yield return new WaitForSeconds(0.5f);

            // A chest: its lock is picked, its lid opens, and one thing after another comes to light.
            yield return OpenChest(128, "silver_chalice");
            yield return new WaitForSeconds(0.45f);
            yield return Shot("bag-01-looking-through-it");
            yield return Until(() => _raid.Box == null || !_raid.Box.HasUnseen, "all of it is seen");
            yield return new WaitForSeconds(0.3f);
            yield return Shot("bag-02-all-seen");
            int dear = Enumerable.Range(0, _page.InBox.Count).OrderByDescending(i => _page.InBox[i].Wide * _page.InBox[i].High).First();
            Point(_page.BoxGrid, dear, true);
            yield return Shot("bag-03-what-it-is");
            Point(_page.BoxGrid, dear, false);
            _page.TakeAll();
            yield return new WaitForSeconds(1f);
            yield return Shot("bag-04-emptied");

            // Another one, when the bag is nearly full.
            foreach (string id in new[] { "golden_idol", "illuminated_book", "pewter_tankard", "pewter_tankard", "gold_candlestick", "bronze_bell", "silver_goblet", "pearl_necklace", "bone_dice" })
                _raid.Bag.Take(id, 1);
            yield return OpenChest(150, "gold_candlestick");
            yield return Until(() => _raid.Box == null || !_raid.Box.HasUnseen, "all of it is seen");
            _page.TakeAll();
            yield return new WaitForSeconds(0.3f);
            yield return Shot("bag-05-no-room");
            _page.Close();
            yield return new WaitForSeconds(0.3f);
            yield return Shot("bag-06-something-left");

            // Junk goes down on the floor.
            LookAt(_player.transform.position + _chest.transform.forward * 3f + Vector3.up * 0.3f);
            yield return new WaitForSeconds(0.3f);
            _page.Open();
            foreach (GridStore.Block junk in _page.InBag.Where(b => b.Id == "pewter_tankard" || b.Id == "bronze_bell").ToArray()) _raid.PutAway(junk);
            yield return new WaitForSeconds(0.2f);
            yield return Shot("bag-07-on-the-floor");
            _page.Close();
            GroundSack sack = FindFirstObjectByType<GroundSack>();
            if (sack != null)
            {
                LookAt(sack.InteractPoint);
                yield return new WaitForSeconds(0.4f);
                yield return Shot("bag-08-a-sack");
            }

            // A treasure in the open that is too big for what is left.
            while (_raid.Bag.Take("golden_idol", 1) > 0) { }
            while (_raid.Bag.Take("pewter_tankard", 1) > 0) { }
            while (_raid.Bag.Take("bone_dice", 1) > 0) { }
            foreach (TreasurePickup loose in _raid.Pickups)
            {
                if (loose == null || !loose.gameObject.activeInHierarchy || loose.IsTaken) continue;
                StandBefore(loose.transform, loose.InteractPoint, 1.3f);
                yield return new WaitForSeconds(0.5f);
                LookAt(loose.InteractPoint);
                yield return null;
                yield return null;
                // Not from behind a wall or from under the board it stands on.
                Vector3 eyes = _player.Eyes.position, to = loose.InteractPoint - eyes;
                if (_raid.Target != loose || to.y > -0.1f || Physics.Raycast(eyes, to.normalized, to.magnitude - 0.15f, ~0, QueryTriggerInteraction.Ignore)) continue;
                yield return Shot("bag-09-no-room-for-it");
                break;
            }

            // The richest place there is.
            foreach (GridStore.Block b in _raid.Bag.Store.Blocks.Where(b => b.Id == "bone_dice" || b.Id == "pewter_tankard").ToArray()) _raid.Bag.PutOut(b, b.Count);
            LootInteractable vault = _raid.LootSpots.FirstOrDefault(l => l != null && l.Kind == LootKind.RuneVault);
            if (vault != null)
            {
                StandBefore(vault.transform, vault.InteractPoint, 1.9f);
                vault.Resolve(PuzzleState.Solved, _raid.LootContext());
                yield return Until(() => _page.IsOpen, "the page opens");
                yield return Until(() => _raid.Box == null || !_raid.Box.HasUnseen, "all of it is seen");
                yield return new WaitForSeconds(0.3f);
                yield return Shot("bag-10-a-hoard");
                _page.Close();
            }

            _raid.Extract();
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Shot("bag-11-got-out");
            StashModel home = _raid.Stash;
            GameObject.Find("GoOn").GetComponent<Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(2f);      // the curtain falls and rises
            // The house was loaded again, with the player's own stash: the picture is of what the tour brought home.
            _raid = FindFirstObjectByType<RaidSession>();
            _raid.UseEphemeralStash(home);
            _raid.SelectClass(PlayerClass.Fighter);
            _raid.ShowTab(HubTab.Stash);
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot("bag-12-in-the-stash");

            File.WriteAllText(Path.Combine(_dir, "bag-shots-log.txt"), _log.ToString());
            Application.Quit();
        }

        // Picks the lock of a chest that can be stood before, with so much in it, and waits until the bag page shows it.
        private IEnumerator OpenChest(int gold, string treasure)
        {
            _chest = null;
            foreach (LockedChest chest in _raid.Chests)
            {
                if (chest == null || !chest.gameObject.activeInHierarchy || chest.IsOpen) continue;
                StandBefore(chest.transform, chest.InteractPoint, 1.6f);
                yield return new WaitForSeconds(0.3f);
                float away = Vector3.Distance(_player.Eyes.position, chest.InteractPoint);
                Log($"{chest.name} at {chest.transform.position}: the eyes are {away:0.00} m away.");
                if (away > 2.4f) continue;
                _chest = chest;
                break;
            }
            if (_chest == null) yield break;
            LookAt(_chest.InteractPoint);
            _chest.SetContents(gold, treasure, LockTier.Novice);
            var picks = new ScriptedLockpickInput { Speed = 3000f };
            _raid.Minigame.SetInput(picks);
            if (!_raid.TryStartLockpicking(_chest)) Log("The lock could not be tried.");
            picks.TargetAngle = _raid.Minigame.Model.SweetSpotAngle;
            yield return Until(() => Mathf.Abs(_raid.Minigame.Model.PickAngle - _raid.Minigame.Model.SweetSpotAngle) < 1f, "the pick is where it is to be");
            picks.TensionHeld = true;
            yield return Until(() => _chest.IsOpen, "the lock gives");
            yield return Until(() => _page.IsOpen, "the page opens");
        }

        // Waits for it, but not for ever: a tour that hangs says nothing.
        private IEnumerator Until(Func<bool> done, string what)
        {
            for (float t = 0f; !done(); t += Time.unscaledDeltaTime)
            {
                if (t > 6f)
                {
                    Log($"Waited in vain until {what}: the player stands at {_player.transform.position}, the page is {(_page.IsOpen ? "open" : "shut")}, it may open {_raid.CanPause}.");
                    yield break;
                }
                yield return null;
            }
        }

        private void StandBefore(Transform thing, Vector3 look, float away)
        {
            var body = _player.GetComponent<CharacterController>();
            body.enabled = false;
            _player.transform.position = thing.position + thing.forward * away;
            body.enabled = true;
            LookAt(look);
        }

        private void LookAt(Vector3 point)
        {
            Vector3 to = point - _player.Eyes.position;
            _player.SetViewAngles(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
        }

        // As if the mouse lay on it.
        private static void Point(ItemGrid grid, int index, bool on)
        {
            Button block = grid.Block(index);
            if (block == null) return;
            var mouse = new PointerEventData(EventSystem.current);
            if (on) ExecuteEvents.Execute(block.gameObject, mouse, ExecuteEvents.pointerEnterHandler);
            else ExecuteEvents.Execute(block.gameObject, mouse, ExecuteEvents.pointerExitHandler);
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, name + ".png"));
            Log($"{name}: gold {_raid.Carry?.LootGold}, in the bag {Names(_raid.Bag?.Store)}; beside it {Names(_raid.Box?.Store)}; said \"{_raid.LastMessage}\".");
            yield return new WaitForSecondsRealtime(0.25f);
        }

        private static string Names(GridStore store) => store == null ? "nothing" : string.Join(", ", store.Blocks.Select(b => (b.Seen ? b.Id : "?") + (b.Count > 1 ? " x" + b.Count : "")));

        private void Log(string line)
        {
            _log.AppendLine(line);
            Debug.Log("[Gravelight bag] " + line);
        }
    }
}
