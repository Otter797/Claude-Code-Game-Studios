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
using Gravelight.UI;
using UnityEngine;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Build step 7 evidence: the stash with locked skills, the shop before and after buying an
    /// unlock and selling treasure, a rolled raid with its bell countdown, and the bells releasing
    /// the hunters. Uses an in-memory stash. Starts only when asked: <c>--shop-tour &lt;dir&gt;</c>,
    /// or "Gravelight > Play Shop Tour (Capture Evidence)".
    /// </summary>
    public sealed class ShopTourDirector : MonoBehaviour
    {
        /// <summary>EditorPrefs key holding the evidence directory for a requested run.</summary>
        public const string EditorRequestKey = "Gravelight.ShopTour.EvidenceDir";
        /// <summary>EditorPrefs key: quit the editor when the tour ends.</summary>
        public const string EditorExitKey = "Gravelight.ShopTour.ExitEditor";
        private const int Seed = 20261130;
        // Seconds until the black before the menus has lifted, and until a page's picture has glided into place.
        private const float Opens = 2.5f, Settles = 1f;

        private readonly StringBuilder _log = new StringBuilder();
        private string _dir;
        private bool _exitEditor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string dir = Arg("--shop-tour");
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
            var director = new GameObject(nameof(ShopTourDirector)).AddComponent<ShopTourDirector>();
            director._dir = dir;
            director._exitEditor = exitEditor;
            // Before the raid session's Start: give it a demo stash instead of the player's save.
            var raid = FindFirstObjectByType<RaidSession>();
            if (raid != null)
            {
                var stash = new StashModel();
                stash.AddGold(620);
                foreach ((string id, int n) in new[] { ("reagents", 3), ("bone_dice", 3), ("pry_bar", 1), ("daggers", 1), ("longsword", 1), ("lockpick", 6), ("holy_water", 2), ("jeweled_ring", 2), ("silver_chalice", 1), ("ruby_brooch", 1) })
                    stash.Items.Add(id, n);
                raid.UseEphemeralStash(stash);
            }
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
            var nav = FindFirstObjectByType<ManorNavigator>();
            if (raid == null)
            {
                Debug.LogError("[Gravelight] Shop tour: open AshfordManorGreybox first.");
                Finish();
                yield break;
            }
            Directory.CreateDirectory(_dir);
            Log($"Shop tour started {DateTime.Now:yyyy-MM-dd HH:mm:ss}, Unity {Application.unityVersion}");
            yield return new WaitForSecondsRealtime(Opens);
            foreach (PlayerClass cls in new[] { PlayerClass.Ranger, PlayerClass.Rogue, PlayerClass.Wizard, PlayerClass.Fighter })
            {
                raid.SelectClass(cls);
                yield return new WaitForSecondsRealtime(Settles);
                yield return Shot("menu-00-home-" + cls.ToString().ToLowerInvariant());
            }
            var settings = raid.GetComponent<PauseMenu>();
            settings.Open();
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot("menu-09-settings");
            settings.Close();
            Log($"Stash: {raid.Stash.Gold} gold. Charge unlocked: {raid.IsUnlocked(raid.ChosenClass, SkillId.Charge)}; slotting it: {raid.ToggleSkill(SkillId.Charge)}.");
            raid.ShowTab(HubTab.Character);
            yield return new WaitForSecondsRealtime(Settles);
            yield return Shot("step7-01-stash-locked-skills");
            raid.ShowTab(HubTab.Lobby);
            yield return new WaitForSecondsRealtime(Settles);
            yield return Shot("menu-01-lobby");
            raid.ShowTab(HubTab.Stash);
            Log($"Packed reagents: {raid.PackAdd("reagents")}; put a lockpick back: {raid.PackRemove("lockpick")}.");
            Log($"Free placement: reagents to the bag's bottom right {raid.MoveInBag("reagents", 8, 4)}; holy water to the stash's bottom right {raid.MoveInStash("holy_water", 11, 13)}.");
            yield return new WaitForSecondsRealtime(Settles);
            yield return Shot("menu-02-stash");
            raid.ShowTab(HubTab.Character);
            yield return new WaitForSecondsRealtime(Settles);
            yield return Shot("menu-03-character");
            raid.ShowTab(HubTab.Trader);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot("menu-04-trader");
            string[] merchantShots = { "menu-05-apothecary", "menu-06-fence", "menu-07-trainer", "menu-08-watch", "menu-10-armourer" };
            for (int i = 0; i < merchantShots.Length; i++)
            {
                raid.SelectMerchant(i + 1);
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Shot(merchantShots[i]);
            }
            raid.SelectMerchant(0);

            raid.OpenShop();
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot("step7-02-shop");
            int sold = raid.SellAllTreasure();
            Shop.Result unlock = raid.BuyUnlock(SkillId.Charge);
            Shop.Result picks = raid.BuyItem("lockpick");
            Log($"Sold treasure for {sold}; unlock Charge: {unlock}; lockpicks: {picks}; gold now {raid.Stash.Gold}.");
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot("step7-03-shop-after-buying");
            raid.ShowTab(HubTab.Character);
            Log($"Slot Charge now: {raid.ToggleSkill(SkillId.Charge)}; skills {string.Join(", ", raid.ChosenSkills)}.");
            yield return new WaitForSecondsRealtime(Settles);
            yield return Shot("step7-04-stash-charge-slotted");

            var before = BanditAI.Living.ToList();
            raid.SetSeed(Seed);
            bool began = raid.BeginRaid();
            yield return new WaitForSeconds(0.5f);
            var present = BanditAI.Living.ToList();
            var perRoom = new SortedDictionary<string, string>();
            foreach (BanditAI b in before)
            {
                string room = nav != null ? nav.RoomName(b.transform.position) : "?";
                perRoom.TryGetValue(room, out string s);
                perRoom[room] = (s ?? "") + (present.Contains(b) ? "X" : ".");
            }
            Log($"Raid began {began}, seed {raid.LastSeed}: {present.Count} of {before.Count} enemies, "
                + $"{FindObjectsByType<LockedChest>(FindObjectsSortMode.None).Length} chests. By room (X here, . absent): "
                + string.Join(", ", perRoom.Select(p => $"{p.Key} {p.Value}")));
            yield return Shot("step7-05-raid-bell-countdown");

            raid.TollBells();
            yield return new WaitForSeconds(0.6f);
            Log($"Bells: {raid.Hunters.Count} hunters, active and aware: {raid.Hunters.All(h => h.gameObject.activeSelf && h.IsAware)}.");
            yield return Shot("step7-06-bells-hunters-loose");

            File.WriteAllText(Path.Combine(_dir, "step7-shop-tour-log.txt"), _log.ToString());
            yield return new WaitForSecondsRealtime(0.5f);
            Finish();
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
            Debug.Log("[Gravelight shop tour] " + line);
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
