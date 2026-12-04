using System;
using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Raid
{
    /// <summary>
    /// The raid session's randomized contents and its clock (build step 7): which chest spots hold
    /// chests, which enemies turn up and where they stand, and the bells that let the hunters loose.
    /// </summary>
    public sealed partial class RaidSession
    {
        private int? _forcedSeed;
        private RaidClock _clock;
        [SerializeField] private BanditAI[] _hunters = new BanditAI[0];
        private bool _bellsRung;
        private readonly Collider[] _overlap = new Collider[8];

        /// <summary>Raised once when the bells toll (for sound and tests).</summary>
        public event Action BellsTolled;

        /// <summary>The seed the current raid was rolled from (logged, so a raid can be replayed).</summary>
        public int LastSeed { get; private set; }
        /// <summary>True once the bells have tolled this raid (on time or early).</summary>
        public bool BellsRung => _bellsRung;
        /// <summary>The raid's clock, or null before a raid.</summary>
        public RaidClock Clock => _clock;
        /// <summary>The hunters the bells release.</summary>
        public IReadOnlyList<BanditAI> Hunters => _hunters;

        /// <summary>Rolls the next raid from this seed instead of a random one (tests, replays).</summary>
        public void SetSeed(int seed) => _forcedSeed = seed;

        /// <summary>Hunters waiting (inactive) for the bells.</summary>
        public void SetHunters(BanditAI[] hunters)
        {
            _hunters = hunters ?? new BanditAI[0];
            foreach (BanditAI h in _hunters)
                if (h != null) h.gameObject.SetActive(false);
        }

        /// <summary>Lets the hunters loose now (the bells; also used by tests).</summary>
        public void TollBells()
        {
            if (_bellsRung) return;
            _bellsRung = true;
            foreach (BanditAI h in _hunters)
            {
                if (h == null) continue;
                h.gameObject.SetActive(true);
                h.Alert();
            }
            Toast(_hunters.Length > 0 ? "The bells toll. Hunters are loose: get to an exit." : "The bells toll.", 5f);
            BellsTolled?.Invoke();
        }

        private void StartClock()
        {
            _clock = _config.BellTime > 0f ? new RaidClock(_config.BellTime) : null;
        }

        private void TickClock(float dt)
        {
            if (_clock != null && _clock.Tick(dt)) TollBells();
        }

        // Called once at the start of a raid, on a freshly loaded manor.
        private void RandomizeRaid()
        {
            LastSeed = _forcedSeed ?? Environment.TickCount;
            var rng = new System.Random(LastSeed);

            if (_config.ActiveChests > 0 && _config.ActiveChests < _chests.Length)
            {
                bool[] keep = RaidRandomizer.PickSubset(rng, _chests.Length, _config.ActiveChests);
                for (int i = 0; i < _chests.Length; i++)
                    if (_chests[i] != null) _chests[i].gameObject.SetActive(keep[i]);
            }

            var enemies = new List<BanditAI>();
            foreach (BanditAI b in BanditAI.Living)
                if (b != null && Array.IndexOf(_hunters, b) < 0) enemies.Add(b);
            if (enemies.Count == 0) return;

            var rooms = new string[enemies.Count];
            var fixedPlace = new bool[enemies.Count];
            for (int i = 0; i < enemies.Count; i++)
            {
                BanditAI b = enemies[i];
                rooms[i] = _navigator != null ? _navigator.RoomName(b.transform.position) : "";
                // Sleepers carry the pickpocket loot; the Grave Knight guards the treasury.
                fixedPlace[i] = b.IsAsleep || (b.Config != null && b.Config.Kind == EnemyKind.GraveKnight);
            }
            bool[] present = RaidRandomizer.EnemyPresence(rng, rooms, fixedPlace, _config.EnemyChance, _config.MinEnemiesPerRoom);
            for (int i = 0; i < enemies.Count; i++)
            {
                BanditAI b = enemies[i];
                if (!present[i])
                {
                    b.gameObject.SetActive(false);
                    continue;
                }
                if (fixedPlace[i] || _config.EnemyJitter <= 0f) continue;
                for (int attempt = 0; attempt < 6; attempt++)
                {
                    (float x, float z) = RaidRandomizer.Jitter(rng, _config.EnemyJitter);
                    Vector3 to = b.transform.position + new Vector3(x, 0f, z);
                    if (_navigator != null && _navigator.RoomName(to) != rooms[i]) continue;
                    if (Blocked(b, to)) continue;
                    b.Relocate(to);
                    break;
                }
            }
            Physics.SyncTransforms();
            Debug.Log($"[Gravelight] Raid rolled from seed {LastSeed}.");
        }

        // True when something solid other than this enemy or the player stands where it would go.
        private bool Blocked(BanditAI self, Vector3 at)
        {
            // Wide enough that a spot wholly inside a hollow pillar still touches its sides.
            int n = Physics.OverlapCapsuleNonAlloc(at + Vector3.up * 0.75f, at + Vector3.up * 1.6f, 0.7f, _overlap,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = _overlap[i];
                if (c.GetComponentInParent<BanditAI>() == self || c.GetComponentInParent<FighterController>() != null) continue;
                if (c.bounds.max.y < 0.05f) continue;   // the floor
                return true;
            }
            return false;
        }
    }
}
