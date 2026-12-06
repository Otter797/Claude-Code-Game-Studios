using System;
using System.Collections.Generic;
using System.Text;

namespace Gravelight.Core
{
    /// <summary>
    /// What the player has chosen to take from the stash into the next raid: how many of each item.
    /// The plan can ask for more than the stash holds; <see cref="Resolve"/> gives what is really taken.
    /// <example><code>
    /// var plan = new PackPlan(new Dictionary&lt;string, int&gt; { { "lockpick", 3 } });
    /// plan.Add("holy_water", stash.Items);
    /// Dictionary&lt;string, int&gt; taken = plan.Resolve(stash.Items, "longsword");
    /// </code></example>
    /// </summary>
    public sealed class PackPlan
    {
        private readonly Dictionary<string, int> _wanted = new Dictionary<string, int>();

        /// <summary>Starts from <paramref name="start"/> (entries of zero or less are dropped). Null = empty.</summary>
        public PackPlan(IReadOnlyDictionary<string, int> start = null)
        {
            if (start == null) return;
            foreach (KeyValuePair<string, int> pair in start)
                if (!string.IsNullOrEmpty(pair.Key) && pair.Value > 0) _wanted[pair.Key] = pair.Value;
        }

        /// <summary>How many of each item the plan asks for.</summary>
        public IReadOnlyDictionary<string, int> Wanted => _wanted;

        /// <summary>How many of <paramref name="itemId"/> the plan asks for.</summary>
        public int Count(string itemId) => itemId != null && _wanted.TryGetValue(itemId, out int n) ? n : 0;

        /// <summary>Packs one more of <paramref name="itemId"/>.</summary>
        /// <returns>False, with no change, when the stash has no more of it than is already packed.</returns>
        public bool Add(string itemId, ItemLedger stash)
        {
            if (string.IsNullOrEmpty(itemId) || stash == null) return false;
            int have = Count(itemId);
            if (stash.Count(itemId) <= have) return false;
            _wanted[itemId] = have + 1;
            return true;
        }

        /// <summary>Puts one of <paramref name="itemId"/> back.</summary>
        /// <param name="keepOne">An item that must stay packed (the class weapon): its last one is not removed.</param>
        /// <returns>False, with no change, when none is packed or it is the last <paramref name="keepOne"/>.</returns>
        public bool Remove(string itemId, string keepOne = null)
        {
            int have = Count(itemId);
            if (have <= 0 || (itemId == keepOne && have <= 1)) return false;
            if (have == 1) _wanted.Remove(itemId);
            else _wanted[itemId] = have - 1;
            return true;
        }

        /// <summary>
        /// What is really taken: each wanted item as far as the stash has it, and exactly one
        /// <paramref name="weaponId"/> whether or not the stash has it (a raid needs the weapon;
        /// starting the raid fails when it is missing).
        /// </summary>
        public Dictionary<string, int> Resolve(ItemLedger stash, string weaponId)
        {
            var taken = new Dictionary<string, int>();
            foreach (KeyValuePair<string, int> pair in _wanted)
            {
                if (pair.Key == weaponId) continue;
                int count = stash != null ? Math.Min(pair.Value, stash.Count(pair.Key)) : pair.Value;
                if (count > 0) taken[pair.Key] = count;
            }
            if (!string.IsNullOrEmpty(weaponId)) taken[weaponId] = 1;
            return taken;
        }

        /// <summary>The plan as text for the save file: <c>lockpick=3,holy_water=1</c>, in name order.</summary>
        public string Encode()
        {
            var ids = new List<string>(_wanted.Keys);
            ids.Sort(string.CompareOrdinal);
            var sb = new StringBuilder();
            foreach (string id in ids)
            {
                if (sb.Length > 0) sb.Append(',');
                sb.Append(id).Append('=').Append(_wanted[id]);
            }
            return sb.ToString();
        }

        /// <summary>Reads a plan written by <see cref="Encode"/>. Bad entries are skipped.</summary>
        public static PackPlan Decode(string text)
        {
            var wanted = new Dictionary<string, int>();
            if (!string.IsNullOrEmpty(text))
                foreach (string part in text.Split(','))
                {
                    int eq = part.IndexOf('=');
                    if (eq <= 0 || !int.TryParse(part.Substring(eq + 1), out int n) || n <= 0) continue;
                    wanted[part.Substring(0, eq)] = n;
                }
            return new PackPlan(wanted);
        }
    }

    /// <summary>A job from the trader: bring some of an item, get paid more than it sells for. Done once.</summary>
    public readonly struct QuestDef
    {
        /// <summary>Creates a quest.</summary>
        public QuestDef(string id, string itemId, int count, int rewardGold)
        {
            Id = id;
            ItemId = itemId;
            Count = count;
            RewardGold = rewardGold;
        }

        /// <summary>The quest's id (saved when done).</summary>
        public string Id { get; }
        /// <summary>The item wanted.</summary>
        public string ItemId { get; }
        /// <summary>How many.</summary>
        public int Count { get; }
        /// <summary>Gold paid on handing them in.</summary>
        public int RewardGold { get; }
    }

    /// <summary>
    /// The trader's quest rules. A finished quest is remembered in the stash's unlock set as
    /// <c>quest:&lt;id&gt;</c>, so it is saved with everything else.
    /// </summary>
    public static class Quests
    {
        /// <summary>The id a finished quest is saved under.</summary>
        public static string DoneId(string questId) => "quest:" + questId;

        /// <summary>True once the quest has been handed in.</summary>
        public static bool IsDone(StashModel stash, string questId) => stash != null && stash.Unlocks.Has(DoneId(questId));

        /// <summary>True when the stash holds enough of the item and the quest is not done yet.</summary>
        public static bool CanTurnIn(StashModel stash, QuestDef quest) =>
            stash != null && !string.IsNullOrEmpty(quest.Id) && quest.Count > 0 && !IsDone(stash, quest.Id)
            && stash.Items.Count(quest.ItemId) >= quest.Count;

        /// <summary>Hands the items in: they leave the stash, the reward is paid, the quest is done.</summary>
        /// <returns>False, with the stash unchanged, when it cannot be handed in.</returns>
        public static bool TryTurnIn(StashModel stash, QuestDef quest)
        {
            if (!CanTurnIn(stash, quest)) return false;
            stash.Items.TryRemove(quest.ItemId, quest.Count);
            stash.AddGold(quest.RewardGold);
            stash.Unlocks.Add(DoneId(quest.Id));
            return true;
        }
    }
}
