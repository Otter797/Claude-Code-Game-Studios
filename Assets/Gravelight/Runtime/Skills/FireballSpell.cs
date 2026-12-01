using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>Wizard: Fireball. A projectile along the view that bursts on impact, burning everything in the blast.</summary>
    public sealed class FireballSpell : WizardSpell
    {
        /// <inheritdoc />
        public override SkillId Id => SkillId.Fireball;
        /// <inheritdoc />
        public override float ManaCost => Tuning != null ? Tuning.FireballMana : 0f;
        /// <inheritdoc />
        protected override float CooldownSeconds => Tuning.FireballCooldown;
        /// <summary>The last fireball launched.</summary>
        public FireballProjectile LastFireball { get; private set; }

        /// <inheritdoc />
        protected override void Perform()
        {
            Transform eyes = Fighter.Eyes;
            Vector3 from = eyes.position + eyes.forward * 0.6f;
            LastFireball = FireballProjectile.Launch(Fighter, from, eyes.forward, Tuning.FireballSpeed, Tuning.FireballRange,
                Tuning.FireballRadius, Tuning.FireballBlastRadius, SpellDamage(Tuning.FireballDamage), Tuning.FireColor);
        }
    }
}
