using System;
using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.UI;
using UnityEngine;

namespace Gravelight.Raid
{
    /// <summary>
    /// What the player wears. Between raids each class has a choice of its own out of the stash, kept in the save file; a raid begins in it,
    /// and like all that is brought it is lost with a death. In a raid a piece that is found can be put on at once: what was worn until then
    /// lies where the new one lay. What a piece does is for the rules to say (<see cref="Outfit"/>), and what there is for the
    /// <see cref="ArmourConfig"/>.
    /// </summary>
    public sealed partial class RaidSession
    {
        private const string WornLinePrefix = "worn";

        // What each class is to wear, by place (null = nothing there), once the player has chosen for it.
        private readonly Dictionary<PlayerClass, string[]> _toWear = new Dictionary<PlayerClass, string[]>();

        /// <summary>A piece of armour was put on or taken off; with its id.</summary>
        public event Action<string> Dressed;

        private ArmourConfig Armour => _config != null ? _config.Armour : null;

        private bool TryArmour(string itemId, out ArmourItem item)
        {
            item = default;
            return Armour != null && Armour.TryGet(itemId, out item);
        }

        /// <summary>It is a piece of armour.</summary>
        public bool IsArmour(string itemId) => TryArmour(itemId, out _);

        /// <summary>What a piece of armour is made of; null for everything else.</summary>
        public ArmourWeight? WeightOf(string itemId) => TryArmour(itemId, out ArmourItem item) ? item.Piece.Weight : (ArmourWeight?)null;

        /// <summary>It is a piece of armour that the chosen class is able to wear.</summary>
        public bool CanWear(string itemId) => CanWear(ChosenBaseClass, itemId);

        private bool CanWear(ClassConfig cls, string itemId) => cls != null && TryArmour(itemId, out ArmourItem item) && item.Piece.Weight <= cls.HeaviestArmour;

        /// <summary>The item worn there: by the player in a raid, and between raids what the chosen class will go in. Null = nothing.</summary>
        public string WornAt(ArmourPlace place) => CurrentPhase == Phase.Stash && Carry == null ? ToWear(ChosenBaseClass, place) : _player.Outfit.At(place);

        private ArmourPlace PlaceOf(string itemId) => TryArmour(itemId, out ArmourItem item) ? item.Piece.Place : default;

        private bool IsWorn(string itemId)
        {
            for (int p = 0; p < Outfit.Places; p++)
                if (itemId != null && WornAt((ArmourPlace)p) == itemId) return true;
            return false;
        }

        // In hand, or worn: it is carried, but not in the bag.
        private int OnBody(string itemId) => (ChosenClass != null && itemId == ChosenClass.WeaponItemId ? 1 : 0) + (IsWorn(itemId) ? 1 : 0);

        // ---------- between raids ----------

        /// <summary>Puts a piece from the stash on the chosen class (between raids). What it wore there goes back into the stash.</summary>
        /// <returns>False when it is no armour or too heavy for the class, when the stash has none, or when it is worn already.</returns>
        public bool Wear(string itemId)
        {
            if (CurrentPhase != Phase.Stash || Stash == null || !CanWear(itemId) || Stash.Items.Count(itemId) <= 0 || IsWorn(itemId)) return false;
            TryArmour(itemId, out ArmourItem item);
            Choose(item.Piece.Place, itemId);
            return true;
        }

        private void Choose(ArmourPlace place, string itemId)
        {
            string before = WornAt(place);
            var wishes = new string[Outfit.Places];     // what is lost and has given way to another piece is not wished for any more
            for (int p = 0; p < wishes.Length; p++) wishes[p] = WornAt((ArmourPlace)p);
            wishes[(int)place] = itemId;
            _toWear[ChosenBaseClass.Class] = wishes;
            Dressed?.Invoke(itemId ?? before);
            AfterPackChange();
        }

        // What a class goes in: what was chosen for it, as far as the stash has it. What has been lost gives way to the starter's piece for that place.
        private string ToWear(ClassConfig cls, ArmourPlace place)
        {
            if (cls == null || Armour == null) return null;
            string id = Wishes(cls)[(int)place];
            if (id == null || IsThere(cls, id)) return id;
            return Array.Find(Armour.StarterSet, s => TryArmour(s, out ArmourItem item) && item.Piece.Place == place && IsThere(cls, s));
        }

        private bool IsThere(ClassConfig cls, string itemId) => CanWear(cls, itemId) && (Stash == null || Stash.Items.Count(itemId) > 0);

        // From this session, else from the save file, else the starter set.
        private string[] Wishes(ClassConfig cls)
        {
            if (_toWear.TryGetValue(cls.Class, out string[] chosen)) return chosen;
            string[] ids = Armour.StarterSet;
            foreach (string line in _savedLoadouts)
                if (IsWornLine(line, out PlayerClass whose) && whose == cls.Class) ids = line.Split('|')[2].Split(',');
            var wishes = new string[Outfit.Places];
            foreach (string id in ids)
                if (TryArmour(id, out ArmourItem item)) wishes[(int)item.Piece.Place] = id;
            return wishes;
        }

        // Saved form: "worn|Rogue|leather_cap,leather_boots", beside the packs.
        private void AddWornLines(List<string> lines)
        {
            foreach (KeyValuePair<PlayerClass, string[]> pair in _toWear)
                lines.Add($"{WornLinePrefix}|{pair.Key}|{string.Join(",", Array.FindAll(pair.Value, id => id != null))}");
            foreach (string line in _savedLoadouts)
                if (IsWornLine(line, out PlayerClass whose) && !_toWear.ContainsKey(whose)) lines.Add(line);
        }

        private static bool IsWornLine(string line, out PlayerClass whose)
        {
            whose = default;
            string[] parts = line.Split('|');
            return parts.Length == 3 && parts[0] == WornLinePrefix && Enum.TryParse(parts[1], out whose);
        }

        private void ForgetWorn()
        {
            _toWear.Clear();
            _savedLoadouts.RemoveAll(line => line.StartsWith(WornLinePrefix + "|"));
        }

        // ---------- in and out of a raid ----------

        // What the chosen class goes in. To be asked before the stash gives it out.
        private List<ArmourItem> GoesIn()
        {
            var worn = new List<ArmourItem>();
            for (int p = 0; p < Outfit.Places; p++)
                if (TryArmour(ToWear(ChosenBaseClass, (ArmourPlace)p), out ArmourItem item)) worn.Add(item);
            return worn;
        }

        private void Dress(List<ArmourItem> worn)
        {
            _player.Outfit.Clear();
            foreach (ArmourItem item in worn) _player.Outfit.PutOn(item.Piece);
            ShowHands();
        }

        // Whoever gets out keeps on what they wear.
        private void KeepWearing()
        {
            if (ChosenBaseClass == null || Armour == null) return;
            var wishes = new string[Outfit.Places];
            for (int p = 0; p < wishes.Length; p++) wishes[p] = _player.Outfit.At((ArmourPlace)p);
            _toWear[ChosenBaseClass.Class] = wishes;
        }

        // The gloves are seen on the player's own hands.
        private void ShowHands()
        {
            EnsureCaster();
            if (_caster != null) _caster.Wear(TryArmour(_player.Outfit.At(ArmourPlace.Hands), out ArmourItem gloves) ? gloves.Arms : null);
        }

        // ---------- in a raid ----------

        /// <summary>
        /// Puts on a piece that lies in the bag or in what is being looked through. What was worn in its place lies there then, or wherever
        /// else beside it there is room.
        /// </summary>
        /// <returns>False, with nothing changed, when it cannot be worn.</returns>
        public bool PutOn(GridStore.Block thing)
        {
            if (CurrentPhase != Phase.Raid || thing == null || !TryArmour(thing.Id, out ArmourItem item)) return false;
            bool inBag = Bag != null && Contains(Bag.Store, thing);
            if (!inBag && !IsIn(Box, thing)) return false;
            ArmourPlace place = item.Piece.Place;
            string before = _player.Outfit.At(place);
            if (!CanWear(thing.Id) || before == thing.Id)
            {
                Toast(before == thing.Id ? "You wear one already." : WhyItStays(thing.Id));
                return false;
            }
            (int column, int row, bool turned) = (thing.Column, thing.Row, thing.Turned);
            GridStore store = inBag ? Bag.Store : Box.Store;
            store.Remove(thing, 1);
            if (before != null && Lay(store, before, column, row, turned) == null && Lay(store, before, -1, -1, false) == null)
            {
                Lay(store, thing.Id, column, row, turned);
                Toast($"There is no room for the {ItemName(before).ToLowerInvariant()} that you wear.");
                return false;
            }
            if (!inBag)
            {
                Carry.Gear.Add(thing.Id, 1);
                Count(thing.Id, 1);
                if (before != null)
                {
                    Carry.Gear.TryRemove(before);
                    Count(before, -1);
                }
            }
            _player.Outfit.PutOn(item.Piece);
            AfterDressing(thing.Id);
            return true;
        }

        /// <summary>Takes off what is worn there: between raids into the stash, in a raid into the bag, wherever it has room for it.</summary>
        /// <returns>False when nothing is worn there, or there is no room.</returns>
        public bool TakeOff(ArmourPlace place)
        {
            string id = WornAt(place);
            if (id == null) return false;
            if (CurrentPhase != Phase.Stash) return TakeOffTo(place, true, -1, -1, false);
            Choose(place, null);
            return true;
        }

        /// <summary>
        /// Takes off what is worn there in a raid, and lays it with its top left on a cell (a column below 0: wherever there is room) of the
        /// bag, or of what is being looked through.
        /// </summary>
        /// <returns>False, with nothing changed, when it cannot lie there.</returns>
        public bool TakeOffTo(ArmourPlace place, bool inBag, int column, int row, bool turned)
        {
            string id = _player.Outfit.At(place);
            if (CurrentPhase != Phase.Raid || id == null || Bag == null || !inBag && Box == null) return false;
            Bag.Follow();
            if (inBag ? Lay(Bag.Store, id, column, row, turned) == null : !LayInBox(id, 1, column, row, turned))
            {
                Toast(inBag && column < 0 ? $"No room in your bag for the {ItemName(id).ToLowerInvariant()}." : "No room there.");
                return false;
            }
            if (!inBag) Carry.Gear.TryRemove(id);
            _player.Outfit.TakeOff(place);
            AfterDressing(id);
            return true;
        }

        private GridStore.Block Lay(GridStore store, string itemId, int column, int row, bool turned)
        {
            _config.SizeOf(itemId, out int wide, out int high);
            return column < 0 ? store.Add(itemId, 1, wide, high) : store.Put(itemId, 1, wide, high, column, row, turned);
        }

        private void AfterDressing(string itemId)
        {
            ShowHands();
            Dressed?.Invoke(itemId);
        }

        // ---------- what the pages tell of it ----------

        private static string Covers(ArmourPlace place) =>
            place == ArmourPlace.Head ? "the head" : place == ArmourPlace.Body ? "the body" : place == ArmourPlace.Hands ? "the arms" : "the legs";

        private static string MadeOf(ArmourWeight weight) => weight.ToString();

        // What a piece is and does, for its tile.
        private void Describe(ref PackSlot slot, ArmourItem item, int worth)
        {
            ArmourPiece piece = item.Piece;
            slot.Kind = $"{MadeOf(piece.Weight)}, for {Covers(piece.Place)}";
            slot.Look = MenuKit.LookOf(worth, _shopConfig != null ? _shopConfig.WorthTiers : null);
            slot.Place = piece.Place;
            slot.CanWear = CanWear(piece.ItemId);
            string what = $"Stops {Percent(piece.Stops)} of a blow to {Covers(piece.Place)}.";
            string cost = Weighs(piece.Slows, piece.Heard);
            slot.Note = cost == null ? what : $"{what}\n{cost}.";
            if (!slot.CanWear && ChosenBaseClass != null) slot.Note += $"\n<color={MenuKit.Tag(MenuKit.Warning)}>{WhyItStays(piece.ItemId)}</color>";
        }

        // "Slows you by 3%, heard 8% farther", or null for what weighs nothing.
        private static string Weighs(float slows, float heard)
        {
            string slow = slows > 0f ? $"Slows you by {Percent(slows)}" : null, loud = heard > 0f ? $"heard {Percent(heard)} farther" : null;
            return slow == null ? loud == null ? null : "You are " + loud : loud == null ? slow : $"{slow}, {loud}";
        }

        private static string Percent(float share) => $"{Mathf.RoundToInt(share * 100f)}%";

        /// <summary>What is worn now, for the pages: in a raid, or between raids what the chosen class will go in.</summary>
        public WornView Worn()
        {
            var view = new WornView { Places = new PackSlot[Outfit.Places], Empty = new Sprite[Outfit.Places], Note = "" };
            if (Armour == null) return view;
            float slows = 0f, heard = 0f;
            for (int p = 0; p < Outfit.Places; p++)
            {
                string marks = Armour.FirstFor((ArmourPlace)p);
                view.Empty[p] = marks != null ? ItemIcon(marks) : null;
                if (!TryArmour(WornAt((ArmourPlace)p), out ArmourItem item)) continue;
                view.Places[p] = GridSlot(item.Piece.ItemId, 1);
                view.Places[p].Corner = Percent(item.Piece.Stops);
                slows += item.Piece.Slows;
                heard += item.Piece.Heard;
                view.Any = true;
            }
            view.Note = !view.Any ? "You wear no armour." : Weighs(slows, heard) ?? "It weighs next to nothing.";
            return view;
        }
    }
}
