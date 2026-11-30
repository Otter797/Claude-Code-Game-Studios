using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>Tuning for the bandit cutthroat: simple melee AI.</summary>
    [CreateAssetMenu(menuName = "Gravelight/Bandit Config", fileName = "BanditConfig")]
    public sealed class BanditConfig : ScriptableObject
    {
        [Header("Health")]
        [Min(1f)] public float MaxHealth = 70f;

        [Header("Awareness")]
        [Tooltip("Distance at which an idle bandit notices the player.")]
        [Min(0f)] public float DetectionRadius = 16f;
        [Tooltip("A bandit that notices the player alerts every other bandit within this distance (they work in groups). 0 turns it off.")]
        [Min(0f)] public float AllyAlertRadius = 8f;
        [Tooltip("Bandits only notice the player, alert allies and count as engaged with a clear line of sight (walls block it).")]
        public bool RequireLineOfSight = true;
        [Tooltip("Seconds between line-of-sight checks.")]
        [Min(0.02f)] public float SightCheckInterval = 0.2f;
        [Tooltip("Eye height used for line-of-sight checks, metres.")]
        [Min(0.1f)] public float EyeHeight = 1.6f;
        [Tooltip("An aware bandit that has not seen the player for this long gives up and walks back to its post. 0 = never.")]
        [Min(0f)] public float LoseInterestTime = 8f;
        [Tooltip("A bandit that lost sight of the player stops this far from where it last saw them, and searches.")]
        [Min(0.2f)] public float SearchStopDistance = 1.8f;
        [Tooltip("Speed multiplier while walking back to its post.")]
        [Range(0.1f, 1f)] public float ReturnSpeedFactor = 0.6f;
        [Tooltip("An aware bandit within this distance counts as engaged (for the Overwhelmed rule).")]
        [Min(0f)] public float EngageRadius = 7f;

        [Header("Movement")]
        [Min(0f)] public float MoveSpeed = 3.4f;
        [Min(0f)] public float CircleSpeed = 1.7f;
        [Tooltip("Distance a circling bandit tries to keep from the player.")]
        [Min(0.5f)] public float PreferredDistance = 3.0f;
        [Tooltip("Degrees per second.")]
        [Min(1f)] public float TurnSpeed = 420f;
        [Tooltip("Seconds between random changes of circling direction (min, max).")]
        public Vector2 CircleFlipInterval = new Vector2(1.5f, 3.5f);
        public float Gravity = -20f;

        [Header("Attack")]
        [Min(0.5f)] public float AttackRange = 2.0f;
        [Min(0f)] public float AttackDamage = 16f;
        [Tooltip("Telegraph time before the strike lands — the player's window to block or dodge.")]
        [Min(0f)] public float AttackWindup = 0.65f;
        [Min(0.01f)] public float AttackActive = 0.15f;
        [Min(0f)] public float AttackRecovery = 0.7f;
        [Tooltip("Half-angle in front of the bandit the strike can hit, degrees.")]
        [Range(5f, 180f)] public float AttackArcHalfAngle = 60f;
        [Tooltip("Seconds between attacks per bandit (random between x and y).")]
        public Vector2 AttackCooldown = new Vector2(1.2f, 2.6f);
        [Tooltip("Seconds a bandit may spend closing in before giving up its attack.")]
        [Min(0.1f)] public float CloseInTimeout = 2.0f;
        [Tooltip("How many bandits may attack at the same time; the rest circle.")]
        [Min(1)] public int MaxSimultaneousAttackers = 1;

        [Header("Reactions")]
        [Tooltip("Seconds a bandit is interrupted when hit.")]
        [Min(0f)] public float StaggerDuration = 0.55f;
        [Tooltip("Metres a hit pushes the bandit back.")]
        [Min(0f)] public float HitKnockback = 0.4f;
        [Tooltip("Seconds the death fall takes.")]
        [Min(0.05f)] public float DeathFallTime = 0.5f;
    }
}
