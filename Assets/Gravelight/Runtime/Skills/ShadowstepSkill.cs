using Gravelight.Combat;
using Gravelight.Core;
using Gravelight.Enemies;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>
    /// Rogue: Shadowstep. Teleports behind the enemy under the crosshair (within range, in view),
    /// facing its back, ready for a Backstab. Does not break Vanish.
    /// </summary>
    public sealed class ShadowstepSkill : RogueSkill
    {
        private static readonly float[] Turns = { 0f, 50f, -50f };
        private BanditAI _target;
        private Vector3 _landing;

        /// <inheritdoc />
        public override SkillId Id => SkillId.Shadowstep;
        /// <inheritdoc />
        protected override float CooldownSeconds => Tuning.ShadowstepCooldown;
        /// <summary>The bandit the last cast went behind.</summary>
        public BanditAI LastTarget { get; private set; }

        /// <inheritdoc />
        protected override bool Prepare()
        {
            _target = FindTarget();
            return _target != null && FindLanding(_target, out _landing);
        }

        /// <inheritdoc />
        protected override void Perform()
        {
            var cc = Fighter.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            Fighter.transform.position = _landing;
            if (cc != null) cc.enabled = true;
            Vector3 look = _target.transform.position - _landing;
            look.y = 0f;
            if (look.sqrMagnitude > 0.0001f) Fighter.SetViewAngles(Quaternion.LookRotation(look).eulerAngles.y, 8f);
            LastTarget = _target;
        }

        private BanditAI FindTarget()
        {
            Transform eyes = Fighter.Eyes;
            SkillTargets.Gather(eyes.position, Tuning.ShadowstepRange, Fighter, Targets);
            BanditAI best = null;
            float bestAngle = Tuning.ShadowstepAimAngle;
            foreach (IDamageable d in Targets)
            {
                if (!(d is BanditAI bandit)) continue;
                Vector3 chest = bandit.transform.position + Vector3.up * 1.1f;
                Vector3 to = chest - eyes.position;
                float angle = Vector3.Angle(eyes.forward, to);
                if (angle > bestAngle) continue;
                // In view: the first thing hit on the way is this bandit (or another one).
                if (Physics.Raycast(eyes.position, to.normalized, out RaycastHit hit, to.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && hit.collider.GetComponentInParent<BanditAI>() == null)
                    continue;
                bestAngle = angle;
                best = bandit;
            }
            return best;
        }

        private bool FindLanding(BanditAI target, out Vector3 landing)
        {
            var cc = Fighter.GetComponent<CharacterController>();
            float radius = cc != null ? cc.radius : 0.35f;
            float height = cc != null ? cc.height : 1.8f;
            Vector3 t = target.transform.position;
            Vector3 f = target.transform.forward;
            // Straight behind first, then behind-left and behind-right.
            foreach (float turn in Turns)
            {
                Vector3 facing = Quaternion.Euler(0f, turn, 0f) * f;
                (float x, float z) = ZoneMath.BehindPoint(t.x, t.z, facing.x, facing.z, Tuning.ShadowstepBehind);
                var spot = new Vector3(x, Fighter.transform.position.y, z);
                Vector3 foot = spot + (cc != null ? cc.center + Vector3.down * height * 0.5f : Vector3.zero);   // the capsule's, not the body's
                Vector3 bottom = foot + Vector3.up * (radius + 0.05f);
                Vector3 top = foot + Vector3.up * (height - radius);
                if (cc != null) cc.enabled = false;
                bool blocked = Physics.CheckCapsule(bottom, top, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (cc != null) cc.enabled = true;
                if (blocked) continue;
                landing = spot;
                return true;
            }
            landing = default;
            return false;
        }
    }
}
