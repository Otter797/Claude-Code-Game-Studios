using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>Tuning for the wizard's spells other than Blink (brief Reference A).</summary>
    [CreateAssetMenu(menuName = "Gravelight/Wizard Spells Config", fileName = "WizardSpellsConfig")]
    public sealed class WizardSpellsConfig : ScriptableObject
    {
        [Header("Fireball: a projectile that bursts on impact")]
        [Min(1f)] public float FireballSpeed = 22f;
        [Min(1f)] public float FireballRange = 30f;
        [Min(0.05f)] public float FireballRadius = 0.25f;
        [Tooltip("Burst radius, metres.")]
        [Min(0.5f)] public float FireballBlastRadius = 3f;
        [Min(0f)] public float FireballDamage = 34f;
        [Min(0f)] public float FireballMana = 30f;
        [Min(0f)] public float FireballCooldown = 6f;
        public Color FireColor = new Color(1f, 0.5f, 0.12f);

        [Header("Frost Nova: freezes everything next to you")]
        [Min(0.5f)] public float FrostRadius = 3.5f;
        [Min(0f)] public float FrostDamage = 10f;
        [Tooltip("Seconds enemies stay frozen.")]
        [Min(0f)] public float FrostFreeze = 3f;
        [Min(0f)] public float FrostMana = 35f;
        [Min(0f)] public float FrostCooldown = 16f;
        public Color FrostColor = new Color(0.55f, 0.85f, 1f);

        [Header("Chain Lightning: jumps between up to 3 enemies")]
        [Min(1f)] public float LightningRange = 14f;
        [Tooltip("Half-angle of the aim cone the first target must be inside, degrees.")]
        [Range(5f, 60f)] public float LightningAimAngle = 25f;
        [Min(1)] public int LightningTargets = 3;
        [Min(0.5f)] public float LightningJumpRadius = 6f;
        [Min(0f)] public float LightningDamage = 26f;
        [Tooltip("Damage multiplier per jump.")]
        [Range(0f, 1f)] public float LightningFalloff = 0.8f;
        [Min(0f)] public float LightningMana = 30f;
        [Min(0f)] public float LightningCooldown = 9f;
        public Color LightningColor = new Color(0.75f, 0.8f, 1f);

        [Header("Arcane Ward: a shield that absorbs damage")]
        [Min(0f)] public float WardAmount = 50f;
        [Min(0.5f)] public float WardDuration = 10f;
        [Min(0f)] public float WardMana = 40f;
        [Min(0f)] public float WardCooldown = 20f;

        [Header("Spell Echo (perk)")]
        [Tooltip("Seconds between a spell and its echo.")]
        [Min(0f)] public float EchoDelay = 0.35f;
    }
}
