using UnityEngine;

namespace Gravelight.Combat
{
    /// <summary>A melee hit delivered to an <see cref="IDamageable"/>.</summary>
    public readonly struct Hit
    {
        /// <summary>Creates a hit.</summary>
        public Hit(float damage, Vector3 sourcePosition, GameObject source)
        {
            Damage = damage;
            SourcePosition = sourcePosition;
            Source = source;
        }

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
