using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>Tuning for the rogue's skills other than Vanish (brief Reference A).</summary>
    [CreateAssetMenu(menuName = "Gravelight/Rogue Skills Config", fileName = "RogueSkillsConfig")]
    public sealed class RogueSkillsConfig : ScriptableObject
    {
        [Header("Shadowstep: teleport behind the enemy you are looking at")]
        [Min(1f)] public float ShadowstepRange = 10f;
        [Tooltip("Half-angle of the aim cone a target must be inside, degrees.")]
        [Range(5f, 60f)] public float ShadowstepAimAngle = 30f;
        [Tooltip("Metres behind the target the rogue lands.")]
        [Min(0.5f)] public float ShadowstepBehind = 1.2f;
        [Min(0f)] public float ShadowstepStamina = 15f;
        [Min(0f)] public float ShadowstepCooldown = 12f;

        [Header("Smoke Bomb: a cloud that blocks sight in both directions")]
        [Tooltip("How far ahead the bomb lands at most.")]
        [Min(0f)] public float SmokeThrowRange = 7f;
        [Tooltip("The bomb bursts on the nearest enemy within this many degrees of where you look.")]
        [Range(5f, 90f)] public float SmokeAimAngle = 40f;
        [Min(0.5f)] public float SmokeRadius = 3.5f;
        [Min(0.5f)] public float SmokeDuration = 7f;
        [Min(0f)] public float SmokeStamina = 15f;
        [Min(0f)] public float SmokeCooldown = 20f;
        public Color SmokeColor = new Color(0.55f, 0.56f, 0.6f);

        [Header("Poisoned Blades: weapon hits poison for a while")]
        [Tooltip("Seconds the blades stay poisoned after the skill is used.")]
        [Min(0.5f)] public float PoisonBuffDuration = 12f;
        [Min(0f)] public float PoisonDamagePerSecond = 5f;
        [Tooltip("Seconds each hit's poison lasts (a new hit refreshes it).")]
        [Min(0.1f)] public float PoisonDuration = 5f;
        [Min(0f)] public float PoisonStamina = 10f;
        [Min(0f)] public float PoisonCooldown = 22f;

        [Header("Caltrops: a patch at your feet that slows pursuers")]
        [Min(0.5f)] public float CaltropsRadius = 2.4f;
        [Min(0.5f)] public float CaltropsDuration = 15f;
        [Tooltip("Enemy speed multiplier inside the patch.")]
        [Range(0.05f, 1f)] public float CaltropsSlow = 0.4f;
        [Min(0f)] public float CaltropsStamina = 10f;
        [Min(0f)] public float CaltropsCooldown = 18f;
        public Color CaltropsColor = new Color(0.25f, 0.25f, 0.27f);
    }
}
