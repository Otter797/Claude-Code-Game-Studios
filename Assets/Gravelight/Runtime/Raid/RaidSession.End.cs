using System.Collections.Generic;
using System.Globalization;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Loot;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Raid
{
    /// <summary>
    /// How a raid ends: out through an open exit with all that was found, or dead, or given up, and then all that was carried is lost.
    /// It keeps the account of the raid that the end page (<see cref="EndScreen"/>) shows.
    /// </summary>
    public sealed partial class RaidSession
    {
        // Seconds in which a death is seen before the page comes up.
        private const float DeathIsSeen = 1.2f;

        private readonly Dictionary<string, int> _brought = new Dictionary<string, int>();
        private float _inside;
        private int _felled;
        private EndScreen _end;
        private EndView _account;
        private float _endIn;

        /// <summary>The page at the end of a raid, once it is built (for tests).</summary>
        public EndScreen End => _end;
        /// <summary>What the end page tells of the last raid (for tests).</summary>
        public EndView LastAccount => _account;
        /// <summary>Enemies felled in this raid, by whatever means.</summary>
        public int Felled => _felled;
        /// <summary>Seconds in this raid so far.</summary>
        public float TimeInside => _inside;

        private void BeginTally()
        {
            (_inside, _felled) = (0f, 0);
            _brought.Clear();
            foreach (KeyValuePair<string, int> item in Carry.Gear.Counts) _brought[item.Key] = item.Value;
        }

        private void HandleEnemyFell(BanditAI enemy)
        {
            if (CurrentPhase == Phase.Raid) _felled++;
        }

        /// <summary>Gets out now, through the exit the player stands at (end of the exit channel; also used by tests).</summary>
        public void Extract()
        {
            if (CurrentPhase != Phase.Raid) return;
            CloseWork();
            var exit = Target as ExitPoint;
            _account = Account("You got out", true, "Way out", exit != null ? exit.DisplayName : null);
            LastSummary = RaidResolver.Extract(Stash, Carry);
            KeepWearing();
            Save();
            EndRaid(0f);
        }

        /// <summary>Gives up the raid from the pause menu: like a death, the loot and gear carried are lost.</summary>
        public void AbandonRaid()
        {
            if (CurrentPhase == Phase.Raid) Lose("You gave up", null, 0f);
        }

        private void HandlePlayerDied()
        {
            if (CurrentPhase == Phase.Raid) Lose("You died", WhoDidIt(), DeathIsSeen);
        }

        private void Lose(string title, string killer, float delay)
        {
            CloseWork();
            _account = Account(title, false, "Killed by", killer);
            LastSummary = RaidResolver.Die(Stash, Carry);
            Save();
            EndRaid(delay);
        }

        private void CloseWork()
        {
            if (_lootHost != null && _lootHost.IsActive) _lootHost.Close();
            if (_minigame.IsActive) _minigame.Close("");
        }

        // An enemy, or the thing that was being worked on.
        private string WhoDidIt()
        {
            GameObject by = _player.LastHurtBy;
            if (by == null) return null;
            BanditAI enemy = by.GetComponentInParent<BanditAI>();
            if (enemy != null) return enemy.Config != null ? enemy.Config.DisplayName : null;
            LootInteractable thing = by.GetComponentInParent<LootInteractable>();
            return thing != null ? thing.DisplayName : null;
        }

        // To be made before the carried things go to the stash or are lost.
        private EndView Account(string title, bool gotOut, string how, string name)
        {
            Dictionary<string, int> prices = _shopConfig != null ? _shopConfig.TreasurePrices() : null;
            List<InventoryEntry> gear = InventoryList.Gear(Carry), loot = InventoryList.Loot(Carry, prices);
            int all = InventoryList.HaulValue(Carry, prices), treasure = all - Carry.LootGold;
            string lost = gotOut ? "" : " lost";

            var lines = new List<EndLine> { new EndLine("Place", CurrentMapName) };
            if (!string.IsNullOrEmpty(name)) lines.Add(new EndLine(how, name));
            int seconds = Mathf.FloorToInt(_inside);
            lines.Add(new EndLine("Time inside", $"{seconds / 60}:{seconds % 60:00}"));
            lines.Add(new EndLine("Enemies felled", Sum(_felled)));
            lines.Add(new EndLine("Gold" + (gotOut ? " found" : lost), Sum(Carry.LootGold), MenuKit.Gold, apart: true));
            if (prices != null) lines.Add(new EndLine($"Treasure{lost}, at {FenceName}\u2019s prices", Sum(treasure), MenuKit.Gold));
            if (gotOut && treasure > 0) lines.Add(new EndLine("All in all", Sum(all), MenuKit.Gold));

            // Supplies that were found are finds too, as far as there are more of them than were brought.
            string weapon = ChosenClass != null ? ChosenClass.WeaponItemId : null;
            List<PackSlot> found = SlotsOf(loot), bag = new List<PackSlot>();
            WornView worn = Worn();
            foreach (InventoryEntry e in gear)
            {
                int brought = Mathf.Min(e.Count, Brought(e.ItemId)), inBag = brought - Mathf.Min(brought, OnBody(e.ItemId));
                bool alone = IsArmour(e.ItemId);        // each has a place of its own
                if (inBag > 0) Lie(bag, e.ItemId, inBag, alone);
                if (e.Count > brought) Lie(found, e.ItemId, e.Count - brought, alone);
                // What is worn but was found is a find.
                if (brought == 0 && alone && IsWorn(e.ItemId)) worn.Places[(int)PlaceOf(e.ItemId)] = default;
            }
            var view = new EndView
            {
                Title = title, GotOut = gotOut, Account = lines.ToArray(), Found = found.ToArray(), Bag = bag.ToArray(), Worn = worn,
                Note = gotOut ? $"There are {Sum(Stash.Gold + Carry.LootGold)} gold in your stash now." : $"Your stash is safe, with the {Sum(Stash.Gold)} gold in it.",
                BroughtNote = WhatIsGone(),
            };
            if (gear.Exists(e => e.ItemId == weapon)) view.Weapon = GridSlot(weapon, 1);
            return view;
        }

        private void Lie(List<PackSlot> on, string itemId, int count, bool alone)
        {
            if (!alone) on.Add(GridSlot(itemId, count));
            else
                for (; count > 0; count--) on.Add(GridSlot(itemId, 1));
        }

        private static string Sum(int gold) => gold.ToString("N0", CultureInfo.InvariantCulture);

        private List<PackSlot> SlotsOf(List<InventoryEntry> entries)
        {
            var slots = new List<PackSlot>();
            foreach (InventoryEntry entry in entries) slots.Add(GridSlot(entry.ItemId, entry.Count));
            return slots;
        }

        private int Brought(string itemId) => _brought.TryGetValue(itemId, out int count) ? count : 0;

        // What was brought and is not there any more: used up, or put down somewhere.
        private string WhatIsGone()
        {
            _sb.Clear();
            Tell("Used up: ", id => Brought(id) + Gained(id) - Carry.Gear.Count(id));
            Tell("Left there: ", id => -Gained(id));
            return _sb.ToString();

            void Tell(string what, System.Func<string, int> howMany)
            {
                bool first = true;
                foreach (KeyValuePair<string, int> item in _brought)
                {
                    int count = howMany(item.Key);
                    if (count <= 0) continue;
                    _sb.Append(!first ? ", " : _sb.Length > 0 ? ". " + what : what).Append(ItemName(item.Key).ToLowerInvariant()).Append(Times(count));
                    first = false;
                }
            }
        }

        private void EndRaid(float delay)
        {
            CurrentPhase = Phase.Summary;
            _endIn = delay;
            _screen.Visible = false;
            if (LastSummary.Extracted)
            {
                Time.timeScale = 0f;
                TakePlayerInput();
            }
            SetMenuCursor(true);
            if (delay <= 0f) ShowEnd();
        }

        private void ShowEnd()
        {
            if (_combatHud != null) _combatHud.Hidden = true;
            _end.Show(_account);
        }

        private void UpdateEnd(bool confirm)
        {
            _endIn -= Time.unscaledDeltaTime;
            if (!_end.IsShown && _endIn <= 0f) ShowEnd();
            _end.Tick(Time.unscaledDeltaTime);
            if (confirm && _end.CanLeave) ReturnToStash();
        }

        // To the raid page, on a map laid out anew.
        private void ReturnToStash()
        {
            if (_curtain.IsDown) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0)
            {
                StartCoroutine(Load(CurrentMapName, () => SceneManager.LoadScene(scene.buildIndex)));
                return;
            }
            Time.timeScale = 1f;
            Debug.LogWarning("[Gravelight] Returning to the stash needs the scene in Build Settings (Gravelight > Build Step 1 Greybox adds it).");
        }
    }
}
