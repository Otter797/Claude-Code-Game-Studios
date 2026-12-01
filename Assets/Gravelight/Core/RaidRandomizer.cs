using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>
    /// Rolls a raid's contents on the handmade map (build step 7): which chest spots hold chests,
    /// which enemies turn up (every room keeps at least its minimum), and small position offsets.
    /// Deterministic for a seed, so a reported raid can be replayed.
    /// <example><code>
    /// var rng = new Random(seed);
    /// bool[] chests = RaidRandomizer.PickSubset(rng, 9, 6);
    /// bool[] present = RaidRandomizer.EnemyPresence(rng, roomOfEnemy, keep, 0.75f, 1);
    /// </code></example>
    /// </summary>
    public static class RaidRandomizer
    {
        /// <summary>Exactly <paramref name="pick"/> of <paramref name="count"/> slots, chosen uniformly.</summary>
        public static bool[] PickSubset(Random rng, int count, int pick)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var chosen = new bool[Math.Max(0, count)];
            int k = Math.Max(0, Math.Min(pick, count));
            var order = new int[chosen.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            for (int i = 0; i < k; i++) chosen[order[i]] = true;
            return chosen;
        }

        /// <summary>
        /// Which enemies appear. Each turns up with <paramref name="chance"/>; enemies marked
        /// <paramref name="keep"/> always do; then every room is topped up to
        /// <paramref name="minPerRoom"/> (or all it has) from its absent enemies.
        /// </summary>
        /// <param name="roomOf">Room key of each enemy (any string; equal strings share a room).</param>
        public static bool[] EnemyPresence(Random rng, IReadOnlyList<string> roomOf, IReadOnlyList<bool> keep, float chance, int minPerRoom)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (roomOf == null) throw new ArgumentNullException(nameof(roomOf));
            int n = roomOf.Count;
            var present = new bool[n];
            for (int i = 0; i < n; i++)
                present[i] = (keep != null && i < keep.Count && keep[i]) || rng.NextDouble() < chance;

            var byRoom = new Dictionary<string, List<int>>();
            for (int i = 0; i < n; i++)
            {
                string room = roomOf[i] ?? "";
                if (!byRoom.TryGetValue(room, out List<int> list)) byRoom[room] = list = new List<int>();
                list.Add(i);
            }
            foreach (List<int> members in byRoom.Values)
            {
                int have = 0;
                foreach (int i in members) if (present[i]) have++;
                int need = Math.Min(minPerRoom, members.Count) - have;
                if (need <= 0) continue;
                var absent = new List<int>();
                foreach (int i in members) if (!present[i]) absent.Add(i);
                bool[] add = PickSubset(rng, absent.Count, need);
                for (int a = 0; a < absent.Count; a++) if (add[a]) present[absent[a]] = true;
            }
            return present;
        }

        /// <summary>A random offset within <paramref name="radius"/> on the ground plane, (x, z).</summary>
        public static (float x, float z) Jitter(Random rng, float radius)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            double angle = rng.NextDouble() * Math.PI * 2.0;
            double r = Math.Sqrt(rng.NextDouble()) * radius;
            return ((float)(Math.Cos(angle) * r), (float)(Math.Sin(angle) * r));
        }
    }

    /// <summary>
    /// The raid's clock: after <see cref="BellTime"/> seconds the manor's bells toll once and the
    /// hunters are let loose (the brief's push toward an exit).
    /// </summary>
    public sealed class RaidClock
    {
        /// <summary>Seconds from the raid's start until the bells.</summary>
        public float BellTime { get; }
        /// <summary>Seconds since the raid started.</summary>
        public float Elapsed { get; private set; }
        /// <summary>True once the bells have tolled.</summary>
        public bool BellsTolled { get; private set; }
        /// <summary>Seconds left before the bells (0 after).</summary>
        public float UntilBells => Math.Max(0f, BellTime - Elapsed);

        /// <summary>Creates a clock that tolls at <paramref name="bellTime"/> seconds.</summary>
        public RaidClock(float bellTime)
        {
            if (bellTime <= 0f) throw new ArgumentOutOfRangeException(nameof(bellTime));
            BellTime = bellTime;
        }

        /// <summary>Advances the clock; true on the one tick the bells toll.</summary>
        public bool Tick(float dt)
        {
            if (dt <= 0f) return false;
            Elapsed += dt;
            if (BellsTolled || Elapsed < BellTime) return false;
            BellsTolled = true;
            return true;
        }
    }
}
