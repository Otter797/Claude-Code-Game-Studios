using UnityEngine;

namespace Gravelight.Combat
{
    /// <summary>A melee hit delivered to an <see cref="IDamageable"/>.</summary>
    public readonly struct Hit
    {
        /// <summary>Creates a physical hit.</summary>
        public Hit(float damage, Vector3 sourcePosition, GameObject source) : this(damage, sourcePosition, source, Core.DamageKind.Physical) { }

        /// <summary>Creates a hit of a given kind (fire matters to ghouls).</summary>
        public Hit(float damage, Vector3 sourcePosition, GameObject source, Core.DamageKind kind)
            : this(damage, sourcePosition, source, kind, Core.HitZone.Torso, null, 1f) { }

        /// <summary>A hit that landed on a zone of the body (head, torso, arm, leg).</summary>
        /// <param name="armorCounts">Share of the target's armour that still counts: 1 all of it, 0.5 for a mace.</param>
        /// <param name="interrupts">True for a blow that stops its victim's attack (see <see cref="Core.AttackCommit"/>).</param>
        public Hit(float damage, Vector3 sourcePosition, GameObject source, Core.DamageKind kind, Core.HitZone zone, Vector3? point, float armorCounts = 1f,
            bool interrupts = false)
        {
            Interrupts = interrupts;
            Damage = damage;
            SourcePosition = sourcePosition;
            Source = source;
            Kind = kind;
            Zone = zone;
            Point = point;
            ArmorCounts = armorCounts;
        }

        /// <summary>Physical, fire, frost, lightning, poison.</summary>
        public Core.DamageKind Kind { get; }
        /// <summary>The body zone struck; the receiver applies its own multiplier for it.</summary>
        public Core.HitZone Zone { get; }
        /// <summary>Where it struck, when known.</summary>
        public Vector3? Point { get; }
        /// <summary>Share of the target's armour that still counts (1 = all of it).</summary>
        public float ArmorCounts { get; }

        /// <summary>True for a blow that stops its victim's attack; other hits hurt but let a started swing finish.</summary>
        public bool Interrupts { get; }

        /// <summary>Raw damage before blocking.</summary>
        public float Damage { get; }
        /// <summary>World position of the attacker, for front/back checks and knockback.</summary>
        public Vector3 SourcePosition { get; }
        /// <summary>The attacking object.</summary>
        public GameObject Source { get; }
    }

    /// <summary>Anything a weapon can hit: the player and the bandits.</summary>
    public interface IDamageable
    {
        /// <summary>True once dead; dead targets ignore hits.</summary>
        bool IsDead { get; }

        /// <summary>Applies a hit. Returns what the hit did.</summary>
        Core.DamageResult ReceiveHit(in Hit hit);
    }
}
