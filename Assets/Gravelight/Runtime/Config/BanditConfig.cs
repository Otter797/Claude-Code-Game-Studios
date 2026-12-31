using System;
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
        /// <summary>A quick dagger fighter. After None so saved layouts keep their numbers.</summary>
        Thief,
    }

    /// <summary>What an enemy attack does beyond its blade.</summary>
    public enum EnemyAttackSpecial
    {
        None,
        /// <summary>Steps in fast during the windup (lunge thrust, leap bite).</summary>
        StepIn,
        /// <summary>Only used when the player is blocking; staggers them.</summary>
        ShieldBash,
        /// <summary>A spell instead of a blade: slows the player (interrupted if the caster is hit).</summary>
        Hex,
        /// <summary>The ranged bolt (cultist).</summary>
        Bolt,
        /// <summary>The lunge that ends in a grab (ghoul).</summary>
        Pounce,
    }

    /// <summary>One attack in an enemy's moveset.</summary>
    [Serializable]
    public struct EnemyAttack
    {
        public string Name;
        [Tooltip("The path its weapon takes.")]
        public Gravelight.Core.SwingPath Path;
        [Min(0f)] public float Damage;
        [Tooltip("Seconds of tell before it lands.")]
        [Min(0f)] public float Windup;
        [Min(0.01f)] public float Active;
        [Min(0f)] public float Recovery;
        [Tooltip("From the shoulder to the weapon's tip, metres.")]
        [Min(0.3f)] public float Reach;
        [Tooltip("Used when the player is between these distances, metres (x min, y max).")]
        public Vector2 Range;
        [Tooltip("How often it is picked among the attacks in range.")]
        [Min(0f)] public float Weight;
        [Tooltip("Hits it can land on the player (a double slash: 2, a flurry: 3).")]
        [Min(1)] public int Hits;
        [Tooltip("Height the swing turns about, as a share of the body height (shoulder 0.78; a hound's jaws 0.75 of its height).")]
        [Range(0.1f, 1.5f)] public float PivotHeight;
        public EnemyAttackSpecial Special;
        [Tooltip("StepIn: metres it closes during the windup. Hex: seconds of slow. ShieldBash: seconds of stagger.")]
        [Min(0f)] public float SpecialAmount;
        [Tooltip("Only used once health is below this share (the Grave Knight's combo: 0.5). 1 = always.")]
        [Range(0f, 1f)] public float BelowHealth;
        [Tooltip("The tell's colour: the body flushes to it over the windup.")]
        public Color Tell;
        [Tooltip("Animation clip for this attack (matched by suffix). Empty = the config's AttackClip.")]
        public string Clip;
        [Tooltip("Seconds into Clip where the blow lands (its hand furthest forward). The clip is sped up so that moment meets the end of the windup. 0 = play at normal speed.")]
        [Min(0f)] public float ClipStrikeTime;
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
        [Tooltip("Materials of the model to replace on each body placed, by a fragment of the material's name (the hound's fur, whose cards are cut into tufts). Empty = the model's own.")]
        public MaterialSwap[] ModelSwaps;
        [Tooltip("Legacy animation clip names (matched by suffix). Empty = no clip for that state.")]
        public string IdleClip = "";
        public string WalkClip = "";
        public string RunClip = "";
        public string AttackClip = "";
        public string HitClip = "";
        public string DeathClip = "";
        [Tooltip("Asleep on their feet they only nod: the idle clip goes to and fro between these two moments of it, seconds. Both the same = the whole clip is played.")]
        public Vector2 SleepStretch = new Vector2(1.2f, 1.7f);
        [Tooltip("How long one such nod down and up again takes, seconds.")]
        [Min(0.5f)] public float SleepNod = 3.4f;
        [Tooltip("Metres the model is set lower than its measured bounds say: a skinned model's bounds are padded, which would leave it standing (and lying dead) above the floor.")]
        [Min(0f)] public float ModelSink;
        [Tooltip("Metres the model is lifted as its death clip plays, so the body comes to rest on the floor and not in it (0 = none). Measured when the model is built.")]
        [Min(0f)] public float ModelDeathRise;
        [Tooltip("How tall the model stands in its ready stance, metres (0 = not measured). The player is made this tall, to meet it eye to eye.")]
        [Min(0f)] public float StanceHeight;

        [Tooltip("Places all over the model's skin, by which an arrow finds where to stay. Made by the map builder.")]
        public BodySkin Skin;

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
        [Tooltip("Struggle presses (Space) that break a grab.")]
        [Min(1)] public int GrabPressesToBreak = 5;
        [Header("Health")]
        [Min(1f)] public float MaxHealth = 70f;
        [Tooltip("What sprays from where it is hit: blood red for the living, bone dust for a skeleton. Alpha 0 = nothing.")]
        public Color BloodColor = new Color(0.42f, 0.02f, 0.02f, 1f);
        [Tooltip("It sprays dry crumbs and dust, not drops: bones and graves have no blood in them.")]
        public bool BleedsDust;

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
        [Tooltip("Telegraph time before the strike lands — the player's window to block or step away.")]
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

        [Header("Moveset (design/combat-movesets.md). Empty = the single attack above")]
        public EnemyAttack[] Attacks = new EnemyAttack[0];
        [Tooltip("Half the thickness of its weapon or jaws for hits, metres.")]
        [Min(0.01f)] public float WeaponRadius = 0.06f;
        [Tooltip("Damage taken per body zone: head, torso, arms, legs.")]
        public Gravelight.Core.ZoneMultipliers ZoneDamage = Gravelight.Core.ZoneMultipliers.Default;
        [Tooltip("Four-legged bodies: nose to tail, metres (before scaling).")]
        [Min(0.3f)] public float BodyLength = 1.3f;

        [Header("Reactions")]
        [Tooltip("Seconds a bandit is interrupted when hit.")]
        [Min(0f)] public float StaggerDuration = 0.55f;
        [Tooltip("Metres a hit pushes the bandit back.")]
        [Min(0f)] public float HitKnockback = 0.4f;
        [Tooltip("Seconds the death fall takes.")]
        [Min(0.05f)] public float DeathFallTime = 0.5f;
    }
}
