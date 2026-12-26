using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>
    /// Tuning for the first-person fighter: movement, block, health. There is no stamina, sprint or dodge:
    /// the player survives by spacing, blocking and footwork.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Fighter Config", fileName = "FighterConfig")]
    public sealed class FighterConfig : ScriptableObject
    {
        [Header("Health")]
        [Min(1f)] public float MaxHealth = 100f;

        [Header("Look")]
        [Tooltip("Degrees of rotation per pixel of mouse movement.")]
        [Min(0.001f)] public float MouseSensitivity = 0.08f;
        [Tooltip("Degrees per second at full right-stick deflection.")]
        [Min(1f)] public float GamepadLookSpeed = 180f;
        [Range(10f, 89f)] public float MaxPitch = 85f;

        [Header("Movement")]
        [Min(0f)] public float WalkSpeed = 3.6f;
        [Min(0f)] public float CrouchSpeed = 1.8f;
        [Tooltip("How fast horizontal velocity reaches the target speed (m/s^2).")]
        [Min(0.1f)] public float Acceleration = 30f;
        public float Gravity = -20f;

        [Header("Body")]
        [Min(0.5f)] public float StandingHeight = 1.8f;
        [Min(0.5f)] public float CrouchHeight = 1.1f;
        [Tooltip("Camera distance below the top of the capsule.")]
        [Min(0f)] public float EyeOffsetFromTop = 0.12f;
        [Tooltip("Seconds to blend between standing and crouched height.")]
        [Min(0.01f)] public float CrouchBlendTime = 0.15f;

        [Header("Block (RMB)")]
        [Tooltip("Fraction of damage that reaches health through a block, before weapon, perk and Overwhelmed multipliers.")]
        [Range(0f, 1f)] public float BlockChipDamageFraction = 0.1f;
        [Tooltip("Half-angle of the blocking arc in front of the player, degrees.")]
        [Range(10f, 180f)] public float BlockArcHalfAngle = 70f;
        [Range(0f, 1f)] public float BlockMoveSpeedMultiplier = 0.5f;
        [Tooltip("Move speed multiplier while swinging a weapon.")]
        [Range(0f, 1f)] public float SwingMoveSpeedMultiplier = 0.6f;
        [Tooltip("Move speed multiplier while unable to act (stunned, recovering).")]
        [Range(0f, 1f)] public float StunnedMoveSpeedMultiplier = 0.3f;

        [Header("Getting hit")]
        [Tooltip("Seconds the player cannot act after an unblocked hit.")]
        [Min(0f)] public float HitFlinchDuration = 0.25f;
        [Tooltip("Damage taken per body zone: head, torso, arms, legs.")]
        public Gravelight.Core.ZoneMultipliers ZoneDamage = Gravelight.Core.ZoneMultipliers.Default;
        [Tooltip("Seconds the player cannot act after their swing hits a wall and bounces off.")]
        [Min(0f)] public float WallBounceStun = 0.35f;
    }
}
