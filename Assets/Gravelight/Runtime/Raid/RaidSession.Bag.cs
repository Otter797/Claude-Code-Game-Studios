using System;
using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Loot;
using Gravelight.Player;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Gravelight.Raid
{
    /// <summary>
    /// What is found in a raid. It lies in the thing it was found in until it is taken out, and only what has room in the bag comes along.
    /// What is put down lies on the floor in a sack, which can be looked into again. The bag page (<see cref="UI.InventoryScreen"/>)
    /// shows the bag and what is being looked through side by side, and asks here for everything that is done on it.
    /// </summary>
    public sealed partial class RaidSession
    {
        private const string FloorName = "On the floor", ChestName = "Chest", PurseName = "Purse";

        private readonly Dictionary<Component, LootBox> _boxes = new Dictionary<Component, LootBox>();
        // Of each supply, how many more have been taken out of things than were put down.
        private readonly Dictionary<string, int> _gained = new Dictionary<string, int>();
        private Component _boxAt, _opened;
        private float _openedFor;

        /// <summary>The bag in this raid and where each thing lies in it; null before the first.</summary>
        public RaidBag Bag { get; private set; }
        /// <summary>What is being looked through: what was opened, or the floor before the player. Null while the bag page is closed.</summary>
        public LootBox Box { get; private set; }
        /// <summary>What is being looked through is a thing in the world that was opened, not just the floor.</summary>
        public bool IsAtBox => _boxAt != null && !(_boxAt is GroundSack);

        /// <summary>Something has been opened and is to be looked through now.</summary>
        public event Action BoxOpened;
        /// <summary>A thing came to light, went into the bag, or was put out of it; with its id.</summary>
        public event Action<string> Uncovered, Taken, PutDown;

        /// <summary>For tours and tests: what is found goes into the bag at once, as far as it has room, and no page opens.</summary>
        public bool TakesAllAtOnce { get; set; }

        private void BeginBag()
        {
            LeaveBox();
            foreach (Component at in _boxes.Keys)
                if (at is GroundSack sack && sack != null) Destroy(sack.gameObject);
            _boxes.Clear();
            _gained.Clear();
            _opened = null;
            Bag = new RaidBag(Carry, _config.BagColumns, _config.BagRows, _config.SizeOf, IsSupply, OnBody, IsArmour);
            ItemLayout packed = ChosenClass != null ? BagLayout(ChosenClass) : null;
            Bag.Follow(id => packed != null && packed.TryGet(id, out int column, out int row) ? (column, row, packed.IsTurned(id)) : ((int, int, bool)?)null);
        }

        // Tools, weapons and what is shot: they lie with their like in one block. Everything else found is a treasure.
        private bool IsSupply(string itemId) => itemId != LootInteractable.RelicId && !IsTreasure(itemId);

        // ---------- what is in a thing ----------

        /// <summary>Something is left in <paramref name="at"/>, a thing that has been opened or a sack on the floor.</summary>
        public bool HasMore(Component at) => at != null && _boxes.TryGetValue(at, out LootBox box) && !box.IsEmpty;

        /// <summary>What lies in <paramref name="at"/>, or null when it has not been opened (for tests).</summary>
        public LootBox BoxOf(Component at) => at != null && _boxes.TryGetValue(at, out LootBox box) ? box : null;

        // Fills a thing that was just opened. Some of its gold is made into things worth as much.
        private LootBox Fill(Component at, string called, Vector2Int cells, int gold, float share, List<(string, int)> things)
        {
            var wares = new List<Ware>();
            if (_shopConfig != null)
                foreach (KeyValuePair<string, int> price in _shopConfig.TreasurePrices())
                    if (price.Key != LootInteractable.RelicId) wares.Add(new Ware(price.Key, price.Value));
            var found = new List<string>();
            int coins = FindRoll.Split(gold, share, wares, _config.MostFinds, () => Random.value, found);
            foreach (string id in found) things.Add((id, 1));
            return _boxes[at] = LootBox.Filled(called, cells.x, cells.y, coins, things, _config.SizeOf);
        }

        private float FindsShare => Random.Range(_config.FindsShare.x, _config.FindsShare.y);

        private void OpenChest(LockedChest chest)
        {
            chest.Open();
            _player.NotifyLooted();
            var things = new List<(string, int)>();
            if (!string.IsNullOrEmpty(chest.ItemId)) things.Add((chest.ItemId, 1));
            if (_config.Supplies.Length > 0 && Random.value < _config.SupplyChance)
            {
                ItemCount supply = _config.Supplies[Random.Range(0, _config.Supplies.Length)];
                things.Add((supply.ItemId, Random.Range(1, supply.Count + 1)));
            }
            // Scavenger: more gold and some arrows from every chest.
            PerkModifiers mods = _player.Modifiers;
            var bow = _player.GetComponent<RangedAttack>();
            if (mods.ChestArrows > 0 && bow != null && bow.enabled && bow.Config != null && !string.IsNullOrEmpty(bow.Config.ArrowItemId)) things.Add((bow.Config.ArrowItemId, mods.ChestArrows));
            if (Armour != null && Random.value < Armour.ChestChance && Armour.Found(Random.value) is string armour) things.Add((armour, 1));
            Fill(chest, ChestName, _config.ChestCells, Mathf.RoundToInt(chest.Gold * mods.ChestGold), FindsShare, things);
            if (TakesAllAtOnce) Toast(TakeAtOnce(chest));
            else LookSoon(chest);
        }

        // What a lock or a riddle gives once it is done. Returns what to say of it.
        private string Hoard(LootInteractable at, int gold, string item)
        {
            bool relic = at.Kind == LootKind.CursedRelic;
            var things = new List<(string, int)>();
            if (!string.IsNullOrEmpty(item)) things.Add((item, 1));
            // The relic is itself what the altar is worth; what it does not fetch lies there in coins. And nobody has a goblet in a purse.
            if (relic && _shopConfig != null && _shopConfig.TreasurePrices().TryGetValue(item, out int price)) gold = Mathf.Max(0, gold - price);
            bool purse = at.Kind == LootKind.Pickpocket;
            Fill(at, purse ? PurseName : at.DisplayName, _loot.CellsOf(at.Kind), gold, relic || purse ? 0f : FindsShare, things);
            if (IsInHand(at) || TakesAllAtOnce) return TakeAtOnce(at);
            LookSoon(at);
            return "";
        }

        // Into the bag with all of it that has room, and a word of what it was. What was in the hand already and has no room falls before the feet.
        private string TakeAtOnce(Component at)
        {
            (Box, _boxAt) = (_boxes[at], at);
            Box.UncoverAll();
            var before = new List<GridStore.Block>(Box.Store.Blocks);
            TakeAll();
            _sb.Clear();
            foreach (GridStore.Block b in before)
                if (b.Id == LootBox.Coins) _sb.Insert(0, $"+{b.Count} gold" + (_sb.Length > 0 ? ", " : ""));
                else if (!Contains(Box.Store, b)) _sb.Append(_sb.Length > 0 ? ", " : "").Append(ItemName(b.Id).ToLowerInvariant()).Append(Times(b.Count));
            if (!Box.IsEmpty)
            {
                bool falls = IsInHand(at);
                _sb.Append(_sb.Length > 0 ? ". " : "").Append("No room in your bag for the rest").Append(falls ? ": it lies before you." : ".");
                if (falls)
                {
                    _boxes.Remove(at);
                    _boxes[_boxAt = GroundSack.PutDown(_config, _player)] = Box;
                }
            }
            LeaveBox();
            return _sb.ToString();
        }

        // A purse that was cut off, or the relic from the altar. Everything else stays where it is until it is taken out.
        private static bool IsInHand(Component at) => at is LootInteractable loot && (loot.Kind == LootKind.Pickpocket || loot.Kind == LootKind.CursedRelic);

        private static bool Contains(GridStore store, GridStore.Block block)
        {
            foreach (GridStore.Block b in store.Blocks)
                if (b == block) return true;
            return false;
        }

        // ---------- looking through it ----------

        // Its lid is seen to open first.
        private void LookSoon(Component at) => (_opened, _openedFor) = (at, 0f);

        private void WaitForTheLid()
        {
            if (_opened == null) return;
            _openedFor += Time.deltaTime;
            if (_openedFor < _config.LidOpens) return;
            Component at = _opened;
            _opened = null;
            if (at != null && PointOf(at) is Vector3 point && Vector3.Distance(point, _player.Eyes.position) <= _config.InteractRange + 1f) LookInto(at);
        }

        private static Vector3? PointOf(Component at) =>
            at is LockedChest chest ? chest.InteractPoint : at is LootInteractable loot ? loot.InteractPoint : at is GroundSack sack ? sack.InteractPoint : (Vector3?)null;

        /// <summary>Opens the bag page with what is in <paramref name="at"/> beside the bag.</summary>
        /// <returns>False when nothing is left in it, or something else is being done.</returns>
        public bool LookInto(Component at)
        {
            if (CurrentPhase != Phase.Raid || !HasMore(at) || InventoryOpen || !CanPause) return false;
            LeaveBox();
            (Box, _boxAt) = (_boxes[at], at);
            BoxOpened?.Invoke();
            return true;
        }

        /// <summary>The bag page opens by itself: then the floor lies beside the bag, with the sack that is within reach, if there is one.</summary>
        public void LookAtTheFloor()
        {
            if (Box != null || CurrentPhase != Phase.Raid) return;
            _boxAt = NearestSack();
            Box = _boxAt != null ? _boxes[_boxAt] : new LootBox(FloorName, _config.FloorCells.x, _config.FloorCells.y);
        }

        /// <summary>The bag page was closed.</summary>
        public void LeaveBox()
        {
            if (Box == null) return;
            if (Box.IsEmpty && _boxAt is GroundSack sack)
            {
                _boxes.Remove(sack);
                Destroy(sack.gameObject);
            }
            if (Box.IsEmpty && _boxAt is LockedChest chest) chest.ShowTreasure(false);
            (Box, _boxAt) = (null, null);
        }

        /// <summary>Looks at the next thing in the box that has not been seen yet.</summary>
        /// <returns>False when all of it has been.</returns>
        public bool UncoverNext()
        {
            GridStore.Block next = Box?.Uncover();
            if (next != null) Uncovered?.Invoke(next.Id);
            return next != null;
        }

        // ---------- taking out and putting down ----------

        /// <summary>Takes a thing out of the box into the bag, wherever there is room for it.</summary>
        public bool TakeOut(GridStore.Block thing)
        {
            if (!IsIn(Box, thing)) return false;
            Bag.Follow();
            return Took(thing, Bag.Take(thing.Id, thing.Count));
        }

        /// <summary>Takes a thing out of the box and lays it on a cell of the bag.</summary>
        public bool TakeOutTo(GridStore.Block thing, int column, int row, bool turned)
        {
            if (!IsIn(Box, thing)) return false;
            Bag.Follow();
            return Took(thing, Bag.TakeTo(thing.Id, thing.Count, column, row, turned));
        }

        private bool Took(GridStore.Block thing, int count)
        {
            if (count == 0)
            {
                Toast($"No room in your bag for the {ItemName(thing.Id).ToLowerInvariant()}.");
                return false;
            }
            Box.Store.Remove(thing, count);
            Count(thing.Id, count);
            Taken?.Invoke(thing.Id);
            return true;
        }

        private void Count(string itemId, int more)
        {
            if (!IsSupply(itemId)) return;
            _gained.TryGetValue(itemId, out int so);
            _gained[itemId] = so + more;
        }

        /// <summary>Takes out of the box all that has been seen and has room in the bag, the dearest first.</summary>
        /// <returns>How many blocks went in.</returns>
        public int TakeAll()
        {
            if (Box == null || CurrentPhase != Phase.Raid) return 0;
            Bag.Follow();
            Dictionary<string, int> prices = _shopConfig != null ? _shopConfig.TreasurePrices() : null;
            int Price(GridStore.Block b) => b.Id == LootBox.Coins ? int.MaxValue : prices != null && prices.TryGetValue(b.Id, out int p) ? p : SecondHand(b.Id);
            var things = new List<GridStore.Block>();
            foreach (GridStore.Block b in Box.Store.Blocks)
                if (b.Seen) things.Add(b);
            things.Sort((a, b) => Price(b).CompareTo(Price(a)));
            int went = 0;
            foreach (GridStore.Block thing in things)
            {
                int count = Bag.Take(thing.Id, thing.Count);
                if (count == 0) continue;
                Box.Store.Remove(thing, count);
                Count(thing.Id, count);
                went++;
            }
            if (went > 0) Taken?.Invoke(things[0].Id);
            // While more comes to light the rest may still change: it is said once, at the end.
            if (went < things.Count && !Box.HasUnseen) Toast("No room in your bag for the rest.");
            return went;
        }

        /// <summary>Puts a thing out of the bag into what is being looked through, or down on the floor.</summary>
        public bool PutAway(GridStore.Block thing) => PutAway(thing, -1, -1, false);

        /// <summary>Puts a thing out of the bag with its top left on a cell of what is being looked through.</summary>
        public bool PutAway(GridStore.Block thing, int column, int row, bool turned)
        {
            if (Box == null || Bag == null || CurrentPhase != Phase.Raid || !Contains(Bag.Store, thing)) return false;
            if (!LayInBox(thing.Id, thing.Count, column, row, turned))
            {
                Toast("No room there.");
                return false;
            }
            Bag.PutOut(thing, thing.Count);
            PutDown?.Invoke(thing.Id);
            return true;
        }

        // Into what is being looked through, at a cell or (a column below 0) wherever there is room; supplies lie with their like. What is
        // put down on the floor lies in a sack there.
        private bool LayInBox(string itemId, int count, int column, int row, bool turned)
        {
            GridStore.Block like = IsSupply(itemId) && !IsArmour(itemId) ? Box.Store.Find(itemId) : null;
            _config.SizeOf(itemId, out int wide, out int high);
            if (like != null) Box.Store.Join(like, count);
            else if ((column < 0 ? Box.Store.Add(itemId, count, wide, high) : Box.Store.Put(itemId, count, wide, high, column, row, turned)) == null) return false;
            Count(itemId, -count);
            if (_boxAt == null) _boxes[_boxAt = GroundSack.PutDown(_config, _player)] = Box;
            return true;
        }

        /// <summary>Moves a thing within the bag or within what is being looked through.</summary>
        /// <returns>False, with nothing changed, when it cannot lie there.</returns>
        public bool MoveThing(GridStore.Block thing, int column, int row, bool turned)
        {
            if (CurrentPhase != Phase.Raid || thing == null || !thing.Seen) return false;
            bool moved = Bag != null && Bag.Store.Move(thing, column, row, turned) || Box != null && Box.Store.Move(thing, column, row, turned);
            if (!moved) Toast("No room there.");
            return moved;
        }

        private bool IsIn(LootBox box, GridStore.Block thing) =>
            box != null && Bag != null && CurrentPhase == Phase.Raid && thing != null && thing.Seen && Contains(box.Store, thing);

        // ---------- what lies on the floor ----------

        private GroundSack NearestSack()
        {
            GroundSack nearest = null;
            float best = _config.InteractRange;
            foreach (Component at in _boxes.Keys)
            {
                if (!(at is GroundSack sack)) continue;
                float away = Vector3.Distance(sack.InteractPoint, _player.Eyes.position);
                if (away <= best) (nearest, best) = (sack, away);
            }
            return nearest;
        }

        // Things that have been opened and the sacks on the floor, as long as something is in them.
        private void ConsiderWhatIsLeft(Transform eyes, ref Component best, ref float bestAngle)
        {
            foreach (KeyValuePair<Component, LootBox> box in _boxes)
                if (!box.Value.IsEmpty && box.Key != null && box.Key != _opened && PointOf(box.Key) is Vector3 point) Consider(box.Key, point, eyes, ref best, ref bestAngle);
        }

        private PromptView PromptForBox(Component at)
        {
            LootBox box = _boxes[at];
            string called = at is GroundSack ? "sack" : box.Name.ToLowerInvariant();
            int left = box.Store.Blocks.Count;
            return new PromptView { Key = Interact, Text = $"Look into the {called}", Note = box.HasUnseen ? null : left == 1 ? "one thing left" : $"{left} things left" };
        }

        private PromptView PromptForTreasure(TreasurePickup treasure)
        {
            string called = treasure.DisplayName;
            return NoRoomFor(treasure.ItemId) is string why ? new PromptView { Text = called, Note = why } : new PromptView { Key = Interact, Text = $"Take the {called.ToLowerInvariant()}" };
        }

        // Why one more of it cannot be taken along; null when it can.
        private string NoRoomFor(string itemId)
        {
            if (Bag == null) return null;
            Bag.Follow();
            if (Bag.HasRoomFor(itemId)) return null;
            _config.SizeOf(itemId, out int wide, out int high);
            return $"no room for it in your bag ({wide} by {high})";
        }

        // How many more of a supply have been taken out of things than were put down; less than nothing when it is the other way round.
        private int Gained(string itemId) => _gained.TryGetValue(itemId, out int count) ? count : 0;
    }
}
