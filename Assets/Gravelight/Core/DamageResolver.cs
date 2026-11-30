using System;

namespace Gravelight.Core
{
    /// <summary>What a hit did to its target.</summary>
    public enum HitOutcome
    {
        /// <summary>Unblocked hit: full damage, target staggers.</summary>
        Hit,
        /// <summary>Blocked from the front: chip damage, stamina spent, no stagger.</summary>
        Blocked,
        /// <summary>Block held but stamina ran out: stamina emptied, full damage, target staggers.</summary>
        GuardBroken,
        /// <summary>Target was invulnerable (dodge i-frames): nothing happens.</summary>
        Dodged,
    }

    /// <summary>The defender's situation at the moment a hit lands.</summary>
    public readonly struct DefenseState
    {
        /// <summary>Creates a defense state.</summary>
        public DefenseState(bool isBlocking, bool isInvulnerable, bool attackFromFront, float stamina)
        {
            IsBlocking = isBlocking;
            IsInvulnerable = isInvulnerable;
            AttackFromFront = attackFromFront;
            Stamina = stamina;
        }

        /// <summary>Block (RMB) is held.</summary>
        public bool IsBlocking { get; }
        /// <summary>Dodge invulnerability window is active.</summary>
        public bool IsInvulnerable { get; }
        /// <summary>The attacker is inside the defender's blocking arc.</summary>
        public bool AttackFromFront { get; }
        /// <summary>Defender's current stamina.</summary>
        public float Stamina { get; }
    }

    /// <summary>Block tuning, read from FighterConfig and OverwhelmedConfig.</summary>
    public readonly struct BlockTuning
    {
        /// <summary>Creates block tuning.</summary>
        public BlockTuning(float staminaPerDamage, float chipDamageFraction, float guardCostMultiplier)
        {
            StaminaPerDamage = staminaPerDamage;
            ChipDamageFraction = chipDamageFraction;
            GuardCostMultiplier = guardCostMultiplier;
        }

        /// <summary>Stamina spent per point of blocked damage.</summary>
        public float StaminaPerDamage { get; }
        /// <summary>Fraction of damage that still reaches health through a block (0..1).</summary>
        public float ChipDamageFraction { get; }
        /// <summary>Multiplies the block's stamina cost. 1 normally; above 1 while Overwhelmed, so guard breaks faster.</summary>
        public float GuardCostMultiplier { get; }
    }

    /// <summary>Result of resolving one hit.</summary>
    public readonly struct DamageResult
    {
        /// <summary>Creates a result.</summary>
        public DamageResult(HitOutcome outcome, float healthDamage, float staminaDamage, bool staggers)
        {
            Outcome = outcome;
            HealthDamage = healthDamage;
            StaminaDamage = staminaDamage;
            Staggers = staggers;
        }

        /// <summary>What happened.</summary>
        public HitOutcome Outcome { get; }
        /// <summary>Health to remove from the defender.</summary>
        public float HealthDamage { get; }
        /// <summary>Stamina to drain from the defender.</summary>
        public float StaminaDamage { get; }
        /// <summary>True when the defender should be staggered (interrupted).</summary>
        public bool Staggers { get; }
    }

    /// <summary>
    /// Resolves a melee hit against a defender. Formula:
    /// <code>
    /// blockCost = damage x StaminaPerDamage x GuardCostMultiplier
    /// invulnerable                       -> Dodged      (0 health, 0 stamina)
    /// blocking, from front, cost &lt; stamina -> Blocked     (damage x Chip health, blockCost stamina)
    /// blocking, from front, cost >= stamina -> GuardBroken (full damage, all remaining stamina, stagger)
    /// otherwise                          -> Hit         (full damage, stagger)
    /// </code>
    /// </summary>
    public static class DamageResolver
    {
        /// <summary>Resolves one hit. Negative damage is treated as zero.</summary>
        public static DamageResult Resolve(float damage, DefenseState defense, BlockTuning tuning)
        {
            damage = Math.Max(0f, damage);

            if (defense.IsInvulnerable)
                return new DamageResult(HitOutcome.Dodged, 0f, 0f, false);

            if (defense.IsBlocking && defense.AttackFromFront)
            {
                float cost = damage * Math.Max(0f, tuning.StaminaPerDamage) * Math.Max(0f, tuning.GuardCostMultiplier);
                float stamina = Math.Max(0f, defense.Stamina);
                if (cost < stamina)
                {
                    float chip = damage * Clamp01(tuning.ChipDamageFraction);
                    return new DamageResult(HitOutcome.Blocked, chip, cost, false);
                }

                return new DamageResult(HitOutcome.GuardBroken, damage, stamina, true);
            }

            return new DamageResult(HitOutcome.Hit, damage, 0f, true);
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
