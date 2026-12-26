using System.Collections.Generic;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>
    /// Rules a level's loot interactions follow: which class each is locked to, and that no room
    /// holds two that belong to the same class (so every room offers different classes something).
    /// <example><code>
    /// List&lt;string&gt; clashes = LootRules.SameClassClashes(layout);   // empty when the layout is fair
    /// </code></example>
    /// </summary>
    public static class LootRules
    {
        /// <summary>The class <paramref name="kind"/> is locked to, or null when anyone may use it.</summary>
        public static PlayerClass? ClassOf(LootKind kind)
        {
            switch (kind)
            {
                case LootKind.Safe:
                case LootKind.Pickpocket: return PlayerClass.Rogue;
                case LootKind.TrappedChest:
                case LootKind.HiddenMechanism: return PlayerClass.Ranger;
                case LootKind.AlchemistSeal:
                case LootKind.RitualSkulls: return PlayerClass.Wizard;
                case LootKind.PuzzleBox:
                case LootKind.Winch: return PlayerClass.Fighter;
                default: return null;
            }
        }

        /// <summary>The room (by name) that holds <paramref name="position"/>, or null outside every room.</summary>
        public static string RoomAt(ManorConfig layout, Vector3 position)
        {
            foreach (ManorRoom r in layout.Rooms)
                if (Mathf.Abs(position.x - r.Center.x) <= r.Size.x * 0.5f && Mathf.Abs(position.z - r.Center.y) <= r.Size.y * 0.5f)
                    return r.Name;
            return null;
        }

        /// <summary>
        /// Where each loot spot is: its own position, or for pickpocketing the sleeping enemy it is
        /// lifted from (the spots take <see cref="ManorConfig.SleepingBandits"/> in order).
        /// </summary>
        public static Vector3 PlaceOf(ManorConfig layout, int spot)
        {
            LootSpot s = layout.LootSpots[spot];
            if (s.Kind != LootKind.Pickpocket) return s.Position;
            int nth = 0;
            for (int i = 0; i < spot; i++)
                if (layout.LootSpots[i].Kind == LootKind.Pickpocket) nth++;
            if (layout.SleepingBandits == null || nth >= layout.SleepingBandits.Length) return s.Position;
            int bandit = layout.SleepingBandits[nth];
            return layout.Bandits != null && bandit >= 0 && bandit < layout.Bandits.Length ? layout.Bandits[bandit] : s.Position;
        }

        /// <summary>
        /// Every pair of class-locked loot spots of the same class in the same room, as
        /// "Room: A and B (Class)". Empty when the layout follows the rule.
        /// </summary>
        public static List<string> SameClassClashes(ManorConfig layout)
        {
            var clashes = new List<string>();
            if (layout == null || layout.LootSpots == null) return clashes;
            var first = new Dictionary<(string, PlayerClass), string>();
            for (int i = 0; i < layout.LootSpots.Length; i++)
            {
                PlayerClass? cls = ClassOf(layout.LootSpots[i].Kind);
                if (cls == null) continue;
                string room = RoomAt(layout, PlaceOf(layout, i));
                if (room == null) continue;
                var key = (room, cls.Value);
                if (first.TryGetValue(key, out string other)) clashes.Add($"{room}: {other} and {layout.LootSpots[i].Name} ({cls.Value})");
                else first[key] = layout.LootSpots[i].Name;
            }
            return clashes;
        }
    }
}
