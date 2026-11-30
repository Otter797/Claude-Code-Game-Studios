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
        /// <summary>Version 2 added class weapons (daggers, staff) and the chosen class.</summary>
        public const int CurrentVersion = 2;

        [Serializable]
        private sealed class StashData
        {
            public int Version;
            public string LastClass;
            public int Gold;
            public List<string> ItemIds = new List<string>();
            public List<int> ItemCounts = new List<int>();
        }

        /// <summary>Full path of the stash file for <paramref name="config"/>.</summary>
        public static string PathFor(RaidConfig config) =>
            Path.Combine(Application.persistentDataPath, config.StashFileName);

        /// <summary>A stash holding the config's starter items and gold, plus each class's starter weapons.</summary>
        public static StashModel CreateStarter(RaidConfig config, ClassRoster roster = null)
        {
            var stash = new StashModel();
            stash.AddGold(config.StarterGold);
            foreach (ItemCount item in config.StarterItems)
                if (!string.IsNullOrEmpty(item.ItemId) && item.Count > 0) stash.Items.Add(item.ItemId, item.Count);
            AddClassWeapons(stash, roster, onlyMissing: true);
            return stash;
        }

        private static void AddClassWeapons(StashModel stash, ClassRoster roster, bool onlyMissing)
        {
            if (roster == null) return;
            foreach (ClassConfig c in roster.Classes)
            {
                if (c == null || !c.Playable || string.IsNullOrEmpty(c.WeaponItemId) || c.StarterWeapons <= 0) continue;
                if (onlyMissing && stash.Items.Count(c.WeaponItemId) > 0) continue;
                stash.Items.Add(c.WeaponItemId, c.StarterWeapons);
            }
        }

        /// <summary>Loads the saved stash, or the starter stash when there is no readable save.</summary>
        public static StashModel LoadOrCreate(RaidConfig config, ClassRoster roster = null) =>
            LoadOrCreate(config, roster, out _);

        /// <summary>As <see cref="LoadOrCreate(RaidConfig, ClassRoster)"/>, also returning the class last chosen (or null).</summary>
        public static StashModel LoadOrCreate(RaidConfig config, ClassRoster roster, out string lastClass)
        {
            lastClass = null;
            string path = PathFor(config);
            try
            {
                if (File.Exists(path))
                {
                    var data = JsonUtility.FromJson<StashData>(File.ReadAllText(path));
                    if (data != null)
                    {
                        StashModel stash = FromData(data);
                        lastClass = data.LastClass;
                        // A stash saved before class weapons existed gets the new starter weapons once.
                        if (data.Version < CurrentVersion) AddClassWeapons(stash, roster, onlyMissing: true);
                        return stash;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Gravelight] Could not read the stash at {path}, starting a new one: {e.Message}");
            }
            return CreateStarter(config, roster);
        }

        /// <summary>Writes the stash (and the chosen class) to disk.</summary>
        public static void Save(StashModel stash, RaidConfig config, string lastClass = null)
        {
            var data = new StashData { Version = CurrentVersion, LastClass = lastClass, Gold = stash.Gold };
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
