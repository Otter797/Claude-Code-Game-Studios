using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>The enemy types of the first build (brief Reference C).</summary>
    public enum EnemyKind
    {
        Bandit,
        Cultist,
        Skeleton,
        Ghoul,
        Hound,
        GraveKnight,
        /// <summary>No enemy (an unused spawn point).</summary>
        None,
    }

    /// <summary>
    /// Tuning for one enemy type. Every enemy runs the same AI (BanditAI); this config picks its
    /// body, attacks, senses and defences: the bandit cutthroat, cultist, skeleton warrior, ghoul,
    /// dire hound and the Grave Knight.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Enemy Config", fileName = "BanditConfig")]
    public sealed class BanditConfig : ScriptableObject
    {
        [Header("Type")]
        public EnemyKind Kind = EnemyKind.Bandit;
        public string DisplayName = "Bandit cutthroat";
        [Tooltip("Body colour (alpha 0 = the arena's bandit colour).")]
        public Color BodyColor = new Color(0f, 0f, 0f, 0f);
        [Tooltip("Uniform size of the whole body.")]
        [Min(0.3f)] public float BodyScale = 1f;
        [Tooltip("Body height before scaling, metres (the hound is low).")]
        [Min(0.3f)] public float BodyHeight = 1.8f;
        [Tooltip("Four-legged (the dire hound).")]
        public bool Quadruped;
        [Tooltip("Carries a shield (the skeleton warrior).")]
        public bool Shield;
        [Tooltip("Carries a staff instead of a blade (the cultist).")]
        public bool Staff;

        [Header("Weapon and shield models. Null = greybox shapes")]
        [Tooltip("A sword model for the weapon arm; its blade runs along the model's -X axis.")]
        public GameObject WeaponModel;
        [Min(0.1f)] public float WeaponModelScale = 0.78f;
        public Vector3 WeaponModelEuler = new Vector3(0f, 90f, 0f);
        public GameObject ShieldModel;
        [Min(0.1f)] public float ShieldModelHeight = 0.95f;
        public float ShieldModelYaw = -90f;

        [Header("Model (build step 6). Null = greybox shapes")]
        [Tooltip("A model to show instead of the greybox body; scaled to ModelLength along its longest side.")]
        public GameObject Model;
        [Min(0.1f)] public float ModelLength = 1.8f;
        [Tooltip("Turns the model so its front faces the AI's forward, degrees.")]
        public float ModelYaw;
        [Tooltip("Name fragment of the model parts to size and centre by (so a held sword does not shift the body). Empty = all parts.")]
        public string ModelMeasurePart = "";
        [Tooltip("Legacy animation clip names (matched by suffix). Empty = no clip for that state.")]
        public string IdleClip = "";
        public string WalkClip = "";
        public string RunClip = "";
        public string AttackClip = "";
        public string HitClip = "";
        public string DeathClip = "";

        [Header("Defences")]
        [Tooltip("Chance to block a weapon hit from the front (skeleton's shield).")]
        [Range(0f, 1f)] public float BlockChance;
        [Range(10f, 180f)] public float BlockArcHalfAngle = 70f;
        [Tooltip("Damage taken multiplier (Grave Knight's armour).")]
        [Min(0f)] public float ArmorDamageTaken = 1f;
        [Tooltip("Fire damage taken multiplier (ghoul: weak to fire).")]
        [Min(0f)] public float FireDamageTaken = 1f;
        [Tooltip("Hits dealing less than this (after armour) do not stagger. 0 = every hit staggers.")]
        [Min(0f)] public float MinDamageToStagger;

        [Header("Senses")]
        [Tooltip("Sees an invisible (Vanished) player within this distance: cultists sense, hounds smell. 0 = never.")]
        [Min(0f)] public float SenseInvisibleRadius;
        [Tooltip("When the player vanishes in front of it, it searches this far (min, max metres) from where they stood.")]
        public Vector2 VanishGuessDistance = new Vector2(2.5f, 4.5f);
        [Tooltip("Seconds it searches for a vanished player before giving up (never longer than LoseInterestTime).")]
        [Min(0f)] public float VanishSearchSeconds = 4f;

        [Header("Ranged attack (cultist)")]
        public bool Ranged;
        [Min(1f)] public float RangedRange = 15f;
        [Tooltip("Distance a ranged enemy keeps from the player.")]
        [Min(1f)] public float RangedPreferredDistance = 8f;
        [Min(1f)] public float BoltSpeed = 13f;
        [Min(0f)] public float BoltDamage = 14f;
        public Color BoltColor = new Color(0.7f, 0.3f, 0.9f);

        [Header("Lunge and grab (ghoul)")]
        public bool Lunges;
        [Min(1f)] public float LungeRange = 5.5f;
        [Min(1f)] public float LungeSpeed = 11f;
        [Min(0.1f)] public float GrabSeconds = 2.5f;
        [Min(0f)] public float GrabDamagePerSecond = 12f;
        [Tooltip("Dodge presses that break a grab.")]
        [Min(1)] public int GrabPressesToBreak = 5;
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
