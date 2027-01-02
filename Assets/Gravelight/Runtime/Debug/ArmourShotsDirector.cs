using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using Gravelight.Raid;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Pictures of armour wherever it is seen: worn and lying in the stash, on the raid page, at the merchants, on the player's own hands,
    /// in the bag, in a chest and on the page at the end. From a throwaway stash, with nobody about. Starts only when asked:
    /// <c>--armour-shots &lt;dir&gt;</c>.
    /// </summary>
    public sealed class ArmourShotsDirector : MonoBehaviour
    {
        private const float Settles = 0.9f;
        private const int Mott = 2, Hedda = 5;
        private static readonly string[] Leather = { "leather_cap", "leather_jerkin", "leather_gloves", "leather_boots" };
        private static readonly string[] Mail = { "mail_coif", "mail_hauberk", "mail_gauntlets", "mail_chausses" };
        private static readonly string[] Plate = { "great_helm", "steel_cuirass", "steel_gauntlets", "steel_greaves" };

        private readonly StringBuilder _log = new StringBuilder();
        private readonly ScriptedFighterInput _hands = new ScriptedFighterInput();
        private string _dir;
        private RaidSession _raid;
        private FighterController _player;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "--armour-shots");
            if (at < 0 || at + 1 >= args.Length) return;
            new GameObject(nameof(ArmourShotsDirector)).AddComponent<ArmourShotsDirector>()._dir = args[at + 1];
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(_dir);
            yield return null;
            _raid = FindFirstObjectByType<RaidSession>();
            _player = FindFirstObjectByType<FighterController>();
            var stash = new StashModel();
            stash.AddGold(260);
            foreach ((string id, int n) in new[] { ("longsword", 1), ("longbow", 1), ("daggers", 1), ("staff", 1), ("lockpick", 4), ("holy_water", 2), ("arrows", 20) }) stash.Items.Add(id, n);
            foreach (string id in Leather.Concat(Mail).Concat(Plate)) stash.Items.Add(id, 1);
            _raid.UseEphemeralStash(stash);

            // Between raids.
            yield return Page(PlayerClass.Fighter, HubTab.Stash, "armour-01-in-leather");
            foreach (string id in Plate) Log($"wears {id}: {_raid.Wear(id)}");
            yield return Page(PlayerClass.Fighter, HubTab.Stash, "armour-02-in-plate");
            Point(_raid.StashPage.Worn.Place(ArmourPlace.Body), 0, true);
            yield return Shot("armour-03-what-it-does");
            Point(_raid.StashPage.Worn.Place(ArmourPlace.Body), 0, false);
            yield return Page(PlayerClass.Fighter, HubTab.Character, "armour-04-character");
            yield return Page(PlayerClass.Fighter, HubTab.Lobby, "armour-05-raid-page");
            _raid.SelectClass(PlayerClass.Rogue);
            _raid.ShowTab(HubTab.Stash);
            yield return new WaitForSecondsRealtime(Settles);
            ItemGrid all = _raid.StashPage.StashGrid;
            int mail = Enumerable.Range(0, all.Count).First(i => all.ItemAt(i).Name == _raid.ItemName("mail_hauberk"));
            Point(all, mail, true);
            yield return Shot("armour-06-too-heavy-for-a-rogue");
            Point(all, mail, false);
            _raid.SelectClass(PlayerClass.Fighter);
            _raid.ShowTab(HubTab.Trader);
            foreach ((int merchant, string name) in new[] { (Hedda, "armour-07-the-armourer"), (Mott, "armour-08-mott-buys-it") })
            {
                _raid.SelectMerchant(merchant);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Shot(name);
            }

            // In a raid.
            _raid.SetSeed(4711);
            Log($"begins: {_raid.BeginRaid()}");
            _player.SetInput(_hands);
            foreach (BanditAI enemy in BanditAI.Living.ToArray()) enemy.gameObject.SetActive(false);
            yield return new WaitForSeconds(2.5f);
            yield return Shot("armour-09-on-the-hands");
            var page = _raid.GetComponent<InventoryScreen>();
            page.Open();
            yield return new WaitForSeconds(0.4f);
            yield return Shot("armour-10-in-a-raid");
            page.Close();
            LockedChest chest = _raid.Chests.FirstOrDefault(c => c != null && c.gameObject.activeInHierarchy);
            if (chest != null)
            {
                yield return Open(chest);
                foreach (string id in new[] { "mail_gauntlets", "great_helm" }) _raid.BoxOf(chest)?.Store.Add(id, 1, 2, 2);
                yield return new WaitForSeconds(3f);
                yield return Shot("armour-11-found-in-a-chest");
                Log($"puts on the mail: {_raid.PutOn(_raid.Box?.Store.Blocks.First(b => b.Id == "mail_gauntlets"))}");
                yield return new WaitForSeconds(0.3f);
                yield return Shot("armour-12-put-on");
                page.Close();
                yield return new WaitForSeconds(1f);
                yield return Shot("armour-13-the-new-ones-on-the-hands");
            }
            _raid.Extract();
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Shot("armour-14-got-out");
            File.WriteAllText(Path.Combine(_dir, "armour-shots-log.txt"), _log.ToString());
            Application.Quit();
        }

        private IEnumerator Page(PlayerClass cls, HubTab tab, string name)
        {
            _raid.SelectClass(cls);
            _raid.ShowTab(tab);
            yield return new WaitForSecondsRealtime(Settles);
            yield return Shot(name);
        }

        // Stands before a chest and picks its lock.
        private IEnumerator Open(LockedChest chest)
        {
            var body = _player.GetComponent<CharacterController>();
            body.enabled = false;
            _player.transform.position = chest.transform.position + chest.transform.forward * 1.5f;
            body.enabled = true;
            Vector3 to = chest.InteractPoint - _player.Eyes.position;
            _player.SetViewAngles(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
            yield return new WaitForSeconds(0.5f);
            chest.SetContents(64, "silver_goblet", LockTier.Novice);
            var picks = new ScriptedLockpickInput { Speed = 3000f };
            _raid.Minigame.SetInput(picks);
            Log($"at the lock: {_raid.TryStartLockpicking(chest)}");
            picks.TargetAngle = _raid.Minigame.Model.SweetSpotAngle;
            for (float t = 0f; t < 3f && Mathf.Abs(_raid.Minigame.Model.PickAngle - _raid.Minigame.Model.SweetSpotAngle) > 1f; t += Time.deltaTime) yield return null;
            picks.TensionHeld = true;
            for (float t = 0f; t < 6f && !chest.IsOpen; t += Time.deltaTime) yield return null;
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
            Log($"{name}: wears {string.Join(", ", Enumerable.Range(0, Outfit.Places).Select(p => _raid.WornAt((ArmourPlace)p) ?? "-"))}; said \"{_raid.LastMessage}\".");
            yield return new WaitForSecondsRealtime(0.25f);
        }

        private void Log(string line)
        {
            _log.AppendLine(line);
            Debug.Log("[Gravelight armour] " + line);
        }
    }
}
