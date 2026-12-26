using System;

namespace Gravelight.Core
{
    /// <summary>What kind of harm a hit does (fire matters to ghouls).</summary>
    public enum DamageKind
    {
        Physical,
        Fire,
        Frost,
        Lightning,
        Poison,
    }

    /// <summary>An enemy type's defences (copied from its config).</summary>
    public struct EnemyDefense
    {
        /// <summary>Chance (0-1) to block a hit from the front (skeleton warrior's shield).</summary>
        public float BlockChance;
        /// <summary>Half-angle of the front that the shield covers, degrees.</summary>
        public float BlockArcHalfAngle;
        /// <summary>Damage taken multiplier from armour (Grave Knight).</summary>
        public float ArmorDamageTaken;
        /// <summary>Damage taken multiplier from fire (ghoul: weak to fire).</summary>
        public float FireDamageTaken;
        /// <summary>Hits dealing less than this do not stagger (heavy enemies). 0 = every hit staggers.</summary>
        public float MinDamageToStagger;

        /// <summary>No shield, no armour, no weakness.</summary>
        public static EnemyDefense None => new EnemyDefense { ArmorDamageTaken = 1f, FireDamageTaken = 1f };
    }

    /// <summary>How a hit on an enemy turned out.</summary>
    public readonly struct EnemyHitResult
    {
        public EnemyHitResult(float damage, bool blocked, bool staggers)
        {
            Damage = damage;
            Blocked = blocked;
            Staggers = staggers;
        }

        public float Damage { get; }
        public bool Blocked { get; }
        public bool Staggers { get; }
    }

    /// <summary>
    /// Resolves a hit on an enemy: shield block from the front, armour, fire weakness, the Hunter's
    /// Mark multiplier, and whether it is heavy enough to stagger. Pure, so EditMode tests check it.
    /// <example><code>
    /// EnemyHitResult r = EnemyDamage.Resolve(30f, DamageKind.Fire, angle, Random.value, defense, 1f, canBlock: true);
    /// </code></example>
    /// </summary>
    public static class EnemyDamage
    {
        /// <param name="damage">Incoming damage.</param>
        /// <param name="kind">Physical, fire, ...</param>
        /// <param name="angleFromFacing">Degrees between the enemy's facing and the attacker (0 = in front).</param>
        /// <param name="roll">A random 0-1 for the block chance (injected for tests).</param>
        /// <param name="d">The enemy's defences.</param>
        /// <param name="markMultiplier">Hunter's Mark damage multiplier (1 = unmarked).</param>
        /// <param name="canBlock">False while the enemy is busy (winding up, striking, staggered).</param>
        public static EnemyHitResult Resolve(float damage, DamageKind kind, float angleFromFacing, float roll, EnemyDefense d,
            float markMultiplier, bool canBlock) => Resolve(damage, kind, angleFromFacing, roll, d, markMultiplier, canBlock, 1f, 1f);

        /// <param name="zoneMultiplier">The struck zone's multiplier (head 1.5, limbs 0.6), applied before armour.</param>
        /// <param name="armorCounts">Share of the armour that counts (1 all of it; a mace 0.5).</param>
        public static EnemyHitResult Resolve(float damage, DamageKind kind, float angleFromFacing, float roll, EnemyDefense d,
            float markMultiplier, bool canBlock, float zoneMultiplier, float armorCounts)
        {
            if (damage <= 0f) return new EnemyHitResult(0f, false, false);
            bool fromFront = angleFromFacing <= d.BlockArcHalfAngle;
            bool physical = kind == DamageKind.Physical;
            if (canBlock && physical && fromFront && d.BlockChance > 0f && roll < d.BlockChance)
                return new EnemyHitResult(0f, true, false);

            float armor = 1f - (1f - Math.Max(0f, d.ArmorDamageTaken)) * Math.Max(0f, Math.Min(1f, armorCounts));
            float taken = damage * Math.Max(0f, zoneMultiplier) * armor * Math.Max(0f, markMultiplier);
            if (kind == DamageKind.Fire) taken *= Math.Max(0f, d.FireDamageTaken);
            bool staggers = d.MinDamageToStagger <= 0f || taken >= d.MinDamageToStagger;
            return new EnemyHitResult(taken, false, staggers);
        }
    }

    /// <summary>
    /// The ghoul's grab: the player is held, losing health, until the grab runs out or they break
    /// free by mashing struggle (Space) enough times.
    /// </summary>
    public sealed class GrabModel
    {
        /// <summary>Starts a grab.</summary>
        public GrabModel(float seconds, float damagePerSecond, int pressesToBreak)
        {
            Remaining = Math.Max(0f, seconds);
            DamagePerSecond = Math.Max(0f, damagePerSecond);
            PressesToBreak = Math.Max(1, pressesToBreak);
        }

        public float Remaining { get; private set; }
        public float DamagePerSecond { get; }
        public int PressesToBreak { get; }
        public int Presses { get; private set; }
        /// <summary>True while held.</summary>
        public bool Holding => Remaining > 0f && Presses < PressesToBreak;
        /// <summary>True when the player broke free (rather than the grab running out).</summary>
        public bool BrokeFree => Presses >= PressesToBreak;

        /// <summary>A struggle press; returns true when it breaks the grab.</summary>
        public bool Struggle()
        {
            if (!Holding) return false;
            Presses++;
            return BrokeFree;
        }

        /// <summary>Advances the grab; returns the damage dealt this tick.</summary>
        public float Tick(float deltaTime)
        {
            if (!Holding || deltaTime <= 0f) return 0f;
            float t = Math.Min(deltaTime, Remaining);
            Remaining -= t;
            return DamagePerSecond * t;
        }
    }
}
