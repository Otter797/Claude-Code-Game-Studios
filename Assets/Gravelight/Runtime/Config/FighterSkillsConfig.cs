using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>Tuning for the fighter's five skills (brief Reference A).</summary>
    [CreateAssetMenu(menuName = "Gravelight/Fighter Skills Config", fileName = "FighterSkillsConfig")]
    public sealed class FighterSkillsConfig : ScriptableObject
    {
        [Header("Shield Bash: a short shove that staggers")]
        [Min(0.5f)] public float BashRange = 2.2f;
        [Range(5f, 180f)] public float BashArcHalfAngle = 70f;
        [Min(0f)] public float BashDamage = 8f;
        [Tooltip("Seconds the target is staggered (a normal hit staggers for BanditConfig.StaggerDuration).")]
        [Min(0f)] public float BashStagger = 1.4f;
        [Min(0f)] public float BashKnockback = 1.2f;
        [Min(0f)] public float BashStamina = 20f;
        [Min(0f)] public float BashCooldown = 8f;

        [Header("Whirlwind Cleave: hits everything around you")]
        [Min(0.5f)] public float WhirlwindRadius = 2.8f;
        [Min(0f)] public float WhirlwindDamage = 30f;
        [Min(0f)] public float WhirlwindStamina = 35f;
        [Min(0f)] public float WhirlwindCooldown = 12f;
        [Tooltip("Seconds you cannot act while spinning.")]
        [Min(0f)] public float WhirlwindSelfLock = 0.45f;

        [Header("Charge: rush forward and knock down the first enemy")]
        [Min(0.5f)] public float ChargeDistance = 7f;
        [Min(1f)] public float ChargeSpeed = 14f;
        [Min(0f)] public float ChargeDamage = 20f;
        [Tooltip("Seconds the enemy is knocked down.")]
        [Min(0f)] public float ChargeKnockdown = 2f;
        [Min(0f)] public float ChargeKnockback = 2.5f;
        [Min(0.1f)] public float ChargeHitRadius = 0.9f;
        [Min(0f)] public float ChargeStamina = 25f;
        [Min(0f)] public float ChargeCooldown = 14f;

        [Header("Iron Stance: block everything for a few seconds, reflect some damage")]
        [Min(0.1f)] public float IronStanceDuration = 3f;
        [Range(0f, 1f)] public float IronStanceReflect = 0.3f;
        [Range(0f, 1f)] public float IronStanceMoveMultiplier = 0.5f;
        [Min(0f)] public float IronStanceCooldown = 18f;

        [Header("Battle Cry: nearby weak enemies flee briefly")]
        [Min(1f)] public float BattleCryRadius = 10f;
        [Tooltip("Enemies at or below this fraction of their health flee.")]
        [Range(0f, 1f)] public float BattleCryWeakHealth = 0.5f;
        [Min(0f)] public float BattleCryFleeTime = 4f;
        [Min(0f)] public float BattleCryStamina = 15f;
        [Min(0f)] public float BattleCryCooldown = 25f;
    }
}
