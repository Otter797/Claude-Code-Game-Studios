using System.Collections.Generic;
using Gravelight.Combat;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>Fighter: Shield Bash. A short shove in front that staggers far longer than a normal hit.</summary>
    public sealed class ShieldBashSkill : FighterSkill
    {
        /// <inheritdoc />
        public override SkillId Id => SkillId.ShieldBash;
        /// <inheritdoc />
        protected override float CooldownSeconds => Tuning.BashCooldown;
        /// <inheritdoc />
        protected override float StaminaCost => Tuning.BashStamina;

        /// <inheritdoc />
        protected override void Perform()
        {
            SkillTargets.Gather(Fighter.Eyes.position, Tuning.BashRange, Fighter, Targets);
            foreach (IDamageable t in Targets)
            {
                if (!(t is Component c)) continue;
                if (SkillTargets.PlanarAngle(Fighter.transform.forward, Fighter.transform.position, c.transform.position) > Tuning.BashArcHalfAngle) continue;
                Strike(t, Tuning.BashDamage);
                SkillTargets.AsBandit(t)?.Stagger(Tuning.BashStagger, Fighter.transform.position, Tuning.BashKnockback);
            }
        }
    }
}
