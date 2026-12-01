using Gravelight.Combat;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Game;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>
    /// Rogue: Smoke Bomb. Bursts on the nearest enemy in front of you (within the throw range and
    /// aim cone), else where you look, short of walls. Nobody sees into, out of or through the
    /// cloud, so enemies inside lose you and stop attacking.
    /// </summary>
    public sealed class SmokeBombSkill : RogueSkill
    {
        /// <inheritdoc />
        public override SkillId Id => SkillId.SmokeBomb;
        /// <inheritdoc />
        protected override float CooldownSeconds => Tuning.SmokeCooldown;
        /// <inheritdoc />
        protected override float StaminaCost => Tuning.SmokeStamina;
        /// <summary>The last cloud thrown.</summary>
        public GroundZone LastCloud { get; private set; }

        /// <inheritdoc />
        protected override void Perform()
        {
            Transform eyes = Fighter.Eyes;
            Vector3 point;
            BanditAI nearest = NearestInFront(eyes);
            if (nearest != null)
            {
                point = nearest.transform.position;
            }
            else
            {
                point = eyes.position + eyes.forward * Tuning.SmokeThrowRange;
                if (Physics.Raycast(eyes.position, eyes.forward, out RaycastHit hit, Tuning.SmokeThrowRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    point = hit.point - eyes.forward * 0.3f;
            }
            LastCloud = GroundZone.Spawn(ZoneKind.Smoke, Ground(point), Tuning.SmokeRadius, Tuning.SmokeDuration, 1f, Tuning.SmokeColor);
        }

        private BanditAI NearestInFront(Transform eyes)
        {
            SkillTargets.Gather(eyes.position, Tuning.SmokeThrowRange, Fighter, Targets);
            BanditAI best = null;
            float bestSqr = float.MaxValue;
            foreach (IDamageable d in Targets)
            {
                if (!(d is BanditAI b)) continue;
                Vector3 to = b.transform.position - Fighter.transform.position;
                to.y = 0f;
                Vector3 forward = eyes.forward;
                forward.y = 0f;
                if (Vector3.Angle(forward, to) > Tuning.SmokeAimAngle) continue;
                if (to.sqrMagnitude < bestSqr)
                {
                    bestSqr = to.sqrMagnitude;
                    best = b;
                }
            }
            return best;
        }
    }
}
