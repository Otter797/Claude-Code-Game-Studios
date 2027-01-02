using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>Where a piece of armour is worn. Each place covers one <see cref="HitZone"/> of the body.</summary>
    public enum ArmourPlace
    {
        /// <summary>A cap, a coif or a helm.</summary>
        Head,
        /// <summary>What is worn on the trunk.</summary>
        Body,
        /// <summary>Gloves and gauntlets with their cuffs: they cover the arms.</summary>
        Hands,
        /// <summary>Boots and greaves: they cover the legs.</summary>
        Feet,
    }

    /// <summary>What armour is made of, from the lightest to the heaviest. A class wears everything up to its own weight.</summary>
    public enum ArmourWeight
    {
        Leather,
        Mail,
        Plate,
    }

    /// <summary>One piece of armour, as the rules see it.</summary>
    [Serializable]
    public struct ArmourPiece
    {
        /// <summary>The item it is.</summary>
        public string ItemId;
        /// <summary>Where it is worn.</summary>
        public ArmourPlace Place;
        /// <summary>What it is made of.</summary>
        public ArmourWeight Weight;
        /// <summary>The share of a blow's damage that it stops, on the part of the body it covers: 0 to 1.</summary>
        public float Stops;
        /// <summary>The share of the walking speed that it costs, 0 to 1.</summary>
        public float Slows;
        /// <summary>How much farther its wearer is heard, as a share: 0.1 is a tenth farther.</summary>
        public float Heard;

        /// <summary>A piece of armour.</summary>
        public ArmourPiece(string itemId, ArmourPlace place, ArmourWeight weight, float stops, float slows, float heard)
        {
            (ItemId, Place, Weight) = (itemId, place, weight);
            (Stops, Slows, Heard) = (stops, slows, heard);
        }
    }

    /// <summary>
    /// What somebody wears: one piece of armour in each <see cref="ArmourPlace"/> at most. A piece stops a share of every blow, bite and
    /// arrow that lands on the part of the body it covers, and the heavier it is, the slower and the louder its wearer. It does nothing
    /// against magic, traps or poison. Pure.
    /// <example><code>
    /// var outfit = new Outfit();
    /// string before = outfit.PutOn(helm);                            // what was worn on the head until now, or null
    /// float hurt = outfit.Through(16f, HitZone.Head, DamageKind.Physical, 1f);
    /// float speed = walkSpeed * outfit.MoveSpeed;
    /// </code></example>
    /// </summary>
    public sealed class Outfit
    {
        /// <summary>How many places there are.</summary>
        public const int Places = 4;
        // However much is worn, one still moves.
        private const float LeastSpeed = 0.2f;

        private readonly ArmourPiece[] _worn = new ArmourPiece[Places];     // without an item: nothing is worn there

        /// <summary>Goes up with everything that is put on or taken off.</summary>
        public int Changes { get; private set; }

        /// <summary>The item worn there, or null.</summary>
        public string At(ArmourPlace place)
        {
            string id = _worn[(int)place].ItemId;
            return string.IsNullOrEmpty(id) ? null : id;
        }

        /// <summary>What the piece worn there is made of, or null when nothing is.</summary>
        public ArmourWeight? WeightAt(ArmourPlace place) => At(place) != null ? _worn[(int)place].Weight : (ArmourWeight?)null;

        /// <summary>The heaviest of what is worn, or null when nothing is.</summary>
        public ArmourWeight? Heaviest
        {
            get
            {
                ArmourWeight? most = null;
                foreach (ArmourPiece p in _worn)
                    if (!string.IsNullOrEmpty(p.ItemId) && (most == null || p.Weight > most)) most = p.Weight;
                return most;
            }
        }

        /// <summary>The items worn, from the head down.</summary>
        public IEnumerable<string> Items
        {
            get
            {
                foreach (ArmourPiece p in _worn)
                    if (!string.IsNullOrEmpty(p.ItemId)) yield return p.ItemId;
            }
        }

        /// <summary>One of it is worn.</summary>
        public bool Wears(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            foreach (ArmourPiece p in _worn)
                if (p.ItemId == itemId) return true;
            return false;
        }

        /// <summary>Puts a piece on in its place.</summary>
        /// <returns>The item that was worn there until now, or null.</returns>
        public string PutOn(in ArmourPiece piece)
        {
            if (string.IsNullOrEmpty(piece.ItemId)) throw new ArgumentException("A piece of armour is an item.", nameof(piece));
            string before = At(piece.Place);
            _worn[(int)piece.Place] = piece;
            Changes++;
            return before;
        }

        /// <summary>Takes off what is worn there.</summary>
        /// <returns>The item, or null when nothing was.</returns>
        public string TakeOff(ArmourPlace place)
        {
            string before = At(place);
            if (before == null) return null;
            _worn[(int)place] = default;
            Changes++;
            return before;
        }

        /// <summary>Takes everything off.</summary>
        public void Clear()
        {
            for (int i = 0; i < Places; i++) TakeOff((ArmourPlace)i);
        }

        /// <summary>The place that covers a part of the body.</summary>
        public static ArmourPlace Covering(HitZone zone) => zone switch
        {
            HitZone.Head => ArmourPlace.Head,
            HitZone.Arm => ArmourPlace.Hands,
            HitZone.Leg => ArmourPlace.Feet,
            _ => ArmourPlace.Body,
        };

        /// <summary>The share of a blow that is stopped on a part of the body, 0 to 1.</summary>
        public float Stops(HitZone zone)
        {
            ArmourPiece p = _worn[(int)Covering(zone)];
            return string.IsNullOrEmpty(p.ItemId) ? 0f : Share(p.Stops);
        }

        /// <summary>What is left of a blow once the armour has stopped its part.</summary>
        /// <param name="kind">Only what strikes the body is stopped, not magic.</param>
        /// <param name="counts">The share of the armour that counts against it: 1 all of it, 0.5 for a mace.</param>
        public float Through(float damage, HitZone zone, DamageKind kind, float counts) =>
            kind == DamageKind.Physical ? damage * (1f - Stops(zone) * Share(counts)) : damage;

        /// <summary>What the walking speed is multiplied by.</summary>
        public float MoveSpeed
        {
            get
            {
                float speed = 1f;
                foreach (ArmourPiece p in _worn)
                    if (!string.IsNullOrEmpty(p.ItemId)) speed -= Share(p.Slows);
                return Math.Max(LeastSpeed, speed);
            }
        }

        /// <summary>What the distance at which enemies notice its wearer is multiplied by.</summary>
        public float Heard
        {
            get
            {
                float heard = 1f;
                foreach (ArmourPiece p in _worn)
                    if (!string.IsNullOrEmpty(p.ItemId)) heard += Math.Max(0f, p.Heard);
                return heard;
            }
        }

        private static float Share(float value) => Math.Max(0f, Math.Min(1f, value));
    }
}
