using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>Ranger: Volley. Arrows rain on the spot you aim at for a few seconds.</summary>
    public sealed class VolleySkill : RangerSkill
    {
        /// <inheritdoc />
        public override SkillId Id => SkillId.Volley;
        /// <inheritdoc />
        protected override float CooldownSeconds => Tuning.VolleyCooldown;
        /// <inheritdoc />
        protected override float StaminaCost => Tuning.VolleyStamina;
        /// <summary>The last volley started.</summary>
        public VolleyRain LastVolley { get; private set; }

        /// <inheritdoc />
        protected override void Perform()
        {
            Transform eyes = Fighter.Eyes;
            Vector3 point = eyes.position + eyes.forward * Tuning.VolleyRange;
            // On the first enemy along the aim (a slightly fat line), else the first wall.
            Vector3 end = eyes.position + eyes.forward * Tuning.VolleyRange;
            if (Enemies.EnemyHits.FirstAlong(eyes.position, end, 0.3f, out _, out float along))
                point = Vector3.Lerp(eyes.position, end, along);
            else if (Physics.Raycast(eyes.position, eyes.forward, out RaycastHit hit, Tuning.VolleyRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                point = hit.point - eyes.forward * 0.2f;
            LastVolley = VolleyRain.Begin(Ground(point), Tuning.VolleyRadius, Tuning.VolleyDelay, Tuning.VolleyWaves,
                Tuning.VolleyWaveInterval, Tuning.VolleyDamagePerWave * Fighter.Modifiers.DamageDealt);
        }
    }
}
