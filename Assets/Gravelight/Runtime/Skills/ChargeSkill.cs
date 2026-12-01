using System.Collections.Generic;
using Gravelight.Combat;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>Fighter: Charge. Rushes forward; the first enemy in the way is hit and knocked down.</summary>
    public sealed class ChargeSkill : FighterSkill
    {
        private bool _charging;
        private float _chargeTime;

        /// <inheritdoc />
        public override SkillId Id => SkillId.Charge;
        /// <inheritdoc />
        protected override float CooldownSeconds => Tuning.ChargeCooldown;
        /// <inheritdoc />
        protected override float StaminaCost => Tuning.ChargeStamina;
        /// <inheritdoc />
        public override bool IsActive => _charging;

        /// <inheritdoc />
        protected override void Perform()
        {
            Vector3 dir = Fighter.transform.forward;
            dir.y = 0f;
            dir.Normalize();
            _chargeTime = Tuning.ChargeDistance / Tuning.ChargeSpeed;
            Fighter.ForceMove(dir * Tuning.ChargeSpeed, _chargeTime);
            _charging = true;
        }

        /// <inheritdoc />
        protected override void Update()
        {
            base.Update();
            if (!_charging) return;
            if (!Fighter.IsForcedMoving || Fighter.IsDead)
            {
                _charging = false;
                return;
            }

            Vector3 ahead = Fighter.transform.position + Vector3.up * 1f + Fighter.transform.forward * 0.6f;
            SkillTargets.Gather(ahead, Tuning.ChargeHitRadius, Fighter, Targets);
            foreach (IDamageable t in Targets)
            {
                Strike(t, Tuning.ChargeDamage);
                SkillTargets.AsBandit(t)?.Stagger(Tuning.ChargeKnockdown, Fighter.transform.position, Tuning.ChargeKnockback);
                Fighter.StopForcedMove();
                _charging = false;
                break;
            }
        }
    }
}
