using System.Collections.Generic;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>Base for the ranger's stamina skills: a cooldown, a stamina cost and an optional check before paying.</summary>
    public abstract class RangerSkill : PlayerSkill
    {
        /// <summary>Tuning shared by the ranger's skills.</summary>
        protected RangerSkillsConfig Tuning { get; private set; }
        private CooldownTimer _cooldown;
        /// <summary>Reused target list.</summary>
        protected readonly List<IDamageable> Targets = new List<IDamageable>();

        /// <inheritdoc />
        public override CooldownTimer Cooldown => _cooldown;
        /// <summary>Seconds of cooldown from the tuning.</summary>
        protected abstract float CooldownSeconds { get; }
        /// <summary>Stamina spent per use.</summary>
        protected abstract float StaminaCost { get; }

        /// <summary>Sets the tuning (before Bind).</summary>
        public void SetConfig(RangerSkillsConfig config) => Tuning = config;

        /// <inheritdoc />
        protected override void OnBound() => _cooldown = new CooldownTimer(CooldownSeconds);

        /// <inheritdoc />
        public override bool TryCast()
        {
            if (Tuning == null || _cooldown == null || !_cooldown.IsReady) return false;
            if (Fighter.IsDead || Fighter.IsStunned || Fighter.IsDodging || Fighter.IsForcedMoving) return false;
            if (!Prepare()) return false;
            if (StaminaCost > 0f && !Fighter.Stamina.TrySpend(StaminaCost)) return false;
            Perform();
            _cooldown.Start();
            return true;
        }

        /// <summary>Checks the skill can work right now (a target) before anything is paid.</summary>
        protected virtual bool Prepare() => true;

        /// <summary>The skill's effect.</summary>
        protected abstract void Perform();

        /// <summary>The bandit nearest the crosshair within <paramref name="range"/> and <paramref name="aimAngle"/>, in view; or null.</summary>
        protected BanditAI AimedBandit(float range, float aimAngle)
        {
            Transform eyes = Fighter.Eyes;
            SkillTargets.Gather(eyes.position, range, Fighter, Targets);
            BanditAI best = null;
            float bestAngle = aimAngle;
            foreach (IDamageable d in Targets)
            {
                if (!(d is BanditAI bandit)) continue;
                Vector3 to = bandit.transform.position + Vector3.up * 1.1f - eyes.position;
                float angle = Vector3.Angle(eyes.forward, to);
                if (angle > bestAngle) continue;
                if (Physics.Raycast(eyes.position, to.normalized, out RaycastHit hit, to.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && hit.collider.GetComponentInParent<BanditAI>() == null)
                    continue;
                bestAngle = angle;
                best = bandit;
            }
            return best;
        }

        /// <summary>The floor point under <paramref name="point"/>.</summary>
        protected static Vector3 Ground(Vector3 point)
        {
            if (Physics.Raycast(point + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return hit.point;
            return new Vector3(point.x, 0f, point.z);
        }
    }
}
