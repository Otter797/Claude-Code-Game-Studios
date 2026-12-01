using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>Tuning for the first-person fighter: movement, stamina, dodge, block, health.</summary>
    [CreateAssetMenu(menuName = "Gravelight/Fighter Config", fileName = "FighterConfig")]
    public sealed class FighterConfig : ScriptableObject
    {
        [Header("Health")]
        [Min(1f)] public float MaxHealth = 100f;

        [Header("Stamina")]
        [Min(1f)] public float MaxStamina = 100f;
        [Tooltip("Stamina regained per second once the regen delay has passed.")]
        [Min(0f)] public float StaminaRegenPerSecond = 32f;
        [Tooltip("Seconds after any stamina use before regeneration starts.")]
        [Min(0f)] public float StaminaRegenDelay = 0.8f;

        [Header("Look")]
        [Tooltip("Degrees of rotation per pixel of mouse movement.")]
        [Min(0.001f)] public float MouseSensitivity = 0.08f;
        [Tooltip("Degrees per second at full right-stick deflection.")]
        [Min(1f)] public float GamepadLookSpeed = 180f;
        [Range(10f, 89f)] public float MaxPitch = 85f;

        [Header("Movement")]
        [Min(0f)] public float WalkSpeed = 3.6f;
        [Min(0f)] public float SprintSpeed = 6.2f;
        [Min(0f)] public float CrouchSpeed = 1.8f;
        [Tooltip("Stamina drained per second while sprinting.")]
        [Min(0f)] public float SprintStaminaPerSecond = 16f;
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

        [Header("Dodge (Space)")]
        [Min(0f)] public float DodgeDistance = 3.6f;
        [Min(0.05f)] public float DodgeDuration = 0.35f;
        [Tooltip("Invulnerable for this long from the start of the dodge.")]
        [Min(0f)] public float DodgeInvulnerableTime = 0.25f;
        [Min(0f)] public float DodgeStaminaCost = 24f;
        [Min(0f)] public float DodgeCooldown = 0.15f;

        [Header("Block (RMB)")]
        [Tooltip("Stamina spent per point of blocked damage (before the Overwhelmed multiplier).")]
        [Min(0f)] public float BlockStaminaPerDamage = 1.5f;
        [Tooltip("Fraction of damage that reaches health through a block.")]
        [Range(0f, 1f)] public float BlockChipDamageFraction = 0.1f;
        [Tooltip("Half-angle of the blocking arc in front of the player, degrees.")]
        [Range(10f, 180f)] public float BlockArcHalfAngle = 70f;
        [Range(0f, 1f)] public float BlockMoveSpeedMultiplier = 0.5f;
        [Tooltip("Move speed multiplier while swinging a weapon.")]
        [Range(0f, 1f)] public float SwingMoveSpeedMultiplier = 0.6f;
        [Tooltip("Move speed multiplier while unable to act (stunned, recovering).")]
        [Range(0f, 1f)] public float StunnedMoveSpeedMultiplier = 0.3f;
        [Tooltip("Stick or key push forward needed before sprint starts (0-1).")]
        [Range(0f, 1f)] public float SprintForwardThreshold = 0.1f;
        [Tooltip("Stamina regen multiplier while holding block.")]
        [Range(0f, 1f)] public float BlockRegenMultiplier = 0.35f;

        [Header("Getting hit")]
        [Tooltip("Seconds the player cannot act after an unblocked hit.")]
        [Min(0f)] public float HitFlinchDuration = 0.25f;
        [Tooltip("Seconds the player cannot act after a guard break.")]
        [Min(0f)] public float GuardBreakStunDuration = 1.0f;
    }
}
