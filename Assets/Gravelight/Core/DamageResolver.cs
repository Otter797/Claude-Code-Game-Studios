using System;

namespace Gravelight.Core
{
    /// <summary>What a hit did to its target.</summary>
    public enum HitOutcome
    {
        /// <summary>Unblocked hit: full damage, target staggers.</summary>
        Hit,
        /// <summary>Blocked from the front: chip damage only; staggers only while Overwhelmed.</summary>
        Blocked,
        /// <summary>The hit had no effect (target dead or not yet initialised).</summary>
        NoEffect,
    }

    /// <summary>The defender's situation at the moment a hit lands.</summary>
    public readonly struct DefenseState
    {
        /// <summary>Creates a defense state.</summary>
        public DefenseState(bool isBlocking, bool attackFromFront)
        {
            IsBlocking = isBlocking;
            AttackFromFront = attackFromFront;
        }

        /// <summary>Block (RMB) is held.</summary>
        public bool IsBlocking { get; }
        /// <summary>The attacker is inside the defender's blocking arc.</summary>
        public bool AttackFromFront { get; }
    }

    /// <summary>Block tuning, read from FighterConfig, the weapon, perks and OverwhelmedConfig.</summary>
    public readonly struct BlockTuning
    {
        /// <summary>Creates block tuning.</summary>
        /// <param name="chipDamageFraction">Base fraction of damage that reaches health through a block (0..1).</param>
        /// <param name="chipMultiplier">Multiplies the chip fraction (weapon, perks, Overwhelmed). The product is clamped to 0..1.</param>
        /// <param name="blockStaggers">True when a blocked hit still staggers the defender (Overwhelmed).</param>
        public BlockTuning(float chipDamageFraction, float chipMultiplier = 1f, bool blockStaggers = false)
        {
            ChipDamageFraction = chipDamageFraction;
            ChipMultiplier = chipMultiplier;
            BlockStaggers = blockStaggers;
        }

        /// <summary>Base fraction of damage that still reaches health through a block (0..1).</summary>
        public float ChipDamageFraction { get; }
        /// <summary>Product of every chip multiplier in effect (weapon, perks, Overwhelmed).</summary>
        public float ChipMultiplier { get; }
        /// <summary>True when blocked hits stagger (the Overwhelmed rule).</summary>
        public bool BlockStaggers { get; }
    }

    /// <summary>Result of resolving one hit.</summary>
    public readonly struct DamageResult
    {
        /// <summary>Creates a result.</summary>
        public DamageResult(HitOutcome outcome, float healthDamage, bool staggers)
        {
            Outcome = outcome;
            HealthDamage = healthDamage;
            Staggers = staggers;
        }

        /// <summary>What happened.</summary>
        public HitOutcome Outcome { get; }
        /// <summary>Health to remove from the defender.</summary>
        public float HealthDamage { get; }
        /// <summary>True when the defender should be staggered (interrupted).</summary>
        public bool Staggers { get; }

        /// <summary>A hit that did nothing (dead or uninitialised target).</summary>
        public static DamageResult None => new DamageResult(HitOutcome.NoEffect, 0f, false);
    }

    /// <summary>
    /// Resolves a melee hit against a defender. There is no stamina: a block from the front always holds.
    /// Formula:
    /// <code>
    /// chip = clamp01(ChipDamageFraction x ChipMultiplier)
    /// blocking, attack from front -> Blocked (health damage = damage x chip, staggers = BlockStaggers)
    /// otherwise                   -> Hit     (health damage = damage, staggers)
    /// </code>
    /// </summary>
    public static class DamageResolver
    {
        /// <summary>Resolves one hit. Negative damage is treated as zero.</summary>
        public static DamageResult Resolve(float damage, DefenseState defense, BlockTuning tuning)
        {
            damage = Math.Max(0f, damage);

            if (defense.IsBlocking && defense.AttackFromFront)
            {
                float chip = Clamp01(tuning.ChipDamageFraction * Math.Max(0f, tuning.ChipMultiplier));
                return new DamageResult(HitOutcome.Blocked, damage * chip, tuning.BlockStaggers);
            }

            return new DamageResult(HitOutcome.Hit, damage, true);
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
