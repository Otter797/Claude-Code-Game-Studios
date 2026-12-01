using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>Tuning for the ranger's five skills (brief Reference A).</summary>
    [CreateAssetMenu(menuName = "Gravelight/Ranger Skills Config", fileName = "RangerSkillsConfig")]
    public sealed class RangerSkillsConfig : ScriptableObject
    {
        [Header("Volley: arrow rain on the spot you aim at")]
        [Min(1f)] public float VolleyRange = 25f;
        [Min(0.5f)] public float VolleyRadius = 3.5f;
        [Tooltip("Seconds before the first arrows land.")]
        [Min(0f)] public float VolleyDelay = 0.5f;
        [Min(1)] public int VolleyWaves = 5;
        [Min(0.05f)] public float VolleyWaveInterval = 0.5f;
        [Tooltip("Damage to each enemy in the area per wave (no stagger).")]
        [Min(0f)] public float VolleyDamagePerWave = 7f;
        [Min(0f)] public float VolleyStamina = 25f;
        [Min(0f)] public float VolleyCooldown = 18f;

        [Header("Hunter's Mark: the marked enemy takes more damage and shows through walls")]
        [Min(1f)] public float MarkRange = 30f;
        [Range(5f, 45f)] public float MarkAimAngle = 15f;
        [Min(0.5f)] public float MarkDuration = 12f;
        [Tooltip("Damage taken multiplier while marked.")]
        [Min(1f)] public float MarkDamageTaken = 1.3f;
        [Min(0f)] public float MarkStamina = 10f;
        [Min(0f)] public float MarkCooldown = 15f;

        [Header("Snare Trap: roots the first enemy to step on it")]
        [Min(0.2f)] public float SnareRadius = 0.9f;
        [Min(0.1f)] public float SnareRoot = 3f;
        [Tooltip("Seconds an untouched trap lasts.")]
        [Min(1f)] public float SnareLifetime = 60f;
        [Min(0f)] public float SnareStamina = 10f;
        [Min(0f)] public float SnareCooldown = 14f;

        [Header("Wolf Companion: a wolf that fights beside you")]
        [Min(1f)] public float WolfDuration = 30f;
        [Min(1f)] public float WolfSpeed = 6.5f;
        [Tooltip("Enemies within this distance of you are the wolf's targets.")]
        [Min(1f)] public float WolfHuntRadius = 15f;
        [Min(0f)] public float WolfBiteDamage = 8f;
        [Min(0.1f)] public float WolfBiteInterval = 1.1f;
        [Min(0.5f)] public float WolfBiteRange = 1.4f;
        [Min(0f)] public float WolfStamina = 20f;
        [Min(0f)] public float WolfCooldown = 45f;
        public Color WolfColor = new Color(0.42f, 0.4f, 0.38f);
        [Tooltip("A model for the wolf instead of the greybox shapes (null = shapes). Fitted to WolfModelLength.")]
        public GameObject WolfModel;
        [Min(0.3f)] public float WolfModelLength = 1.5f;
        [Tooltip("Tints the model so the friendly wolf never looks like the enemy hounds (same model).")]
        public Color WolfModelTint = new Color(1f, 0.78f, 0.5f);
        [Tooltip("Legacy clip names on the model, matched by suffix.")]
        public string WolfIdleClip = "Wolf_Normal_BattleStand";
        public string WolfRunClip = "Wolf_Normal_BattleRun";
        public string WolfBiteClip = "DireWolf_Boss_Battle_Skill02_01";

        [Header("Disengage: leap back and loose an arrow")]
        [Min(0.5f)] public float DisengageDistance = 6f;
        [Min(1f)] public float DisengageSpeed = 18f;
        [Tooltip("Draw fraction of the arrow loosed at the end of the leap (with a bow).")]
        [Range(0f, 1f)] public float DisengageShotDraw = 1f;
        [Min(0f)] public float DisengageStamina = 20f;
        [Min(0f)] public float DisengageCooldown = 10f;
    }
}
