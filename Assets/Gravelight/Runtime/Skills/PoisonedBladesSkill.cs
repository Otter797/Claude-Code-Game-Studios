using Gravelight.Combat;
using Gravelight.Core;
using Gravelight.Enemies;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>Rogue: Poisoned Blades. For a while, every weapon hit poisons (damage over time, no stagger).</summary>
    public sealed class PoisonedBladesSkill : RogueSkill
    {
        private float _activeUntil = -1f;

        /// <inheritdoc />
        public override SkillId Id => SkillId.PoisonedBlades;
        /// <inheritdoc />
        protected override float CooldownSeconds => Tuning.PoisonCooldown;
        /// <inheritdoc />
        protected override float StaminaCost => Tuning.PoisonStamina;
        /// <inheritdoc />
        public override bool IsActive => Time.time < _activeUntil;

        /// <inheritdoc />
        protected override void OnBound()
        {
            base.OnBound();
            if (Fighter.Sword != null) Fighter.Sword.OnHitLanded += HandleHit;
        }

        /// <inheritdoc />
        protected override void Perform() => _activeUntil = Time.time + Tuning.PoisonBuffDuration;

        private void HandleHit(IDamageable target, DamageResult result)
        {
            if (!IsActive || !(target is BanditAI bandit) || bandit.IsDead) return;
            bandit.ApplyPoison(Tuning.PoisonDamagePerSecond, Tuning.PoisonDuration);
        }

        private void OnDestroy()
        {
            if (Fighter != null && Fighter.Sword != null) Fighter.Sword.OnHitLanded -= HandleHit;
        }
    }
}
