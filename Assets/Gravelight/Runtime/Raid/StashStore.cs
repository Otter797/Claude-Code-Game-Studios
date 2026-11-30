using System;
using System.Collections.Generic;
using System.IO;
using Gravelight.Config;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Raid
{
    /// <summary>
    /// Saves and loads the stash as JSON under Application.persistentDataPath.
    /// The stash is saved when a raid starts (gear leaves it), and when a raid ends.
    /// Quitting mid-raid therefore loses the carried gear, as dying would.
    /// </summary>
    public static class StashStore
    {
        [Serializable]
        private sealed class StashData
        {
            public int Gold;
            public List<string> ItemIds = new List<string>();
            public List<int> ItemCounts = new List<int>();
        }

        /// <summary>Full path of the stash file for <paramref name="config"/>.</summary>
        public static string PathFor(RaidConfig config) =>
            Path.Combine(Application.persistentDataPath, config.StashFileName);

        /// <summary>A stash holding the config's starter items and gold.</summary>
        public static StashModel CreateStarter(RaidConfig config)
        {
            var stash = new StashModel();
            stash.AddGold(config.StarterGold);
            foreach (ItemCount item in config.StarterItems)
                if (!string.IsNullOrEmpty(item.ItemId) && item.Count > 0) stash.Items.Add(item.ItemId, item.Count);
            return stash;
        }

        /// <summary>Loads the saved stash, or the starter stash when there is no readable save.</summary>
        public static StashModel LoadOrCreate(RaidConfig config)
        {
            string path = PathFor(config);
            try
            {
                if (File.Exists(path))
                {
                    var data = JsonUtility.FromJson<StashData>(File.ReadAllText(path));
                    if (data != null) return FromData(data);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Gravelight] Could not read the stash at {path}, starting a new one: {e.Message}");
            }
            return CreateStarter(config);
        }

        /// <summary>Writes the stash to disk.</summary>
        public static void Save(StashModel stash, RaidConfig config)
        {
            var data = new StashData { Gold = stash.Gold };
            foreach (KeyValuePair<string, int> pair in stash.Items.Counts)
            {
                data.ItemIds.Add(pair.Key);
                data.ItemCounts.Add(pair.Value);
            }

            string path = PathFor(config);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
                File.WriteAllText(path, JsonUtility.ToJson(data, true));
            }
            catch (Exception e)
            {
                Debug.LogError($"[Gravelight] Could not save the stash to {path}: {e.Message}");
            }
        }

        private static StashModel FromData(StashData data)
        {
            var stash = new StashModel();
            stash.AddGold(data.Gold);
            int n = Math.Min(data.ItemIds?.Count ?? 0, data.ItemCounts?.Count ?? 0);
            for (int i = 0; i < n; i++)
                if (!string.IsNullOrEmpty(data.ItemIds[i]) && data.ItemCounts[i] > 0)
                    stash.Items.Add(data.ItemIds[i], data.ItemCounts[i]);
            return stash;
        }
    }
}
