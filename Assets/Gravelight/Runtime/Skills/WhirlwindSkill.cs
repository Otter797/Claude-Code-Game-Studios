using System.Collections.Generic;
using Gravelight.Combat;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>Fighter: Whirlwind Cleave. Hits everything around the fighter; a brief spin locks other actions.</summary>
    public sealed class WhirlwindSkill : FighterSkill
    {
        /// <inheritdoc />
        public override SkillId Id => SkillId.WhirlwindCleave;
        /// <inheritdoc />
        protected override float CooldownSeconds => Tuning.WhirlwindCooldown;
        /// <inheritdoc />
        protected override float StaminaCost => Tuning.WhirlwindStamina;

        /// <inheritdoc />
        protected override void Perform()
        {
            Fighter.LockActions(Tuning.WhirlwindSelfLock);
            SkillTargets.Gather(Fighter.transform.position + Vector3.up, Tuning.WhirlwindRadius, Fighter, Targets);
            foreach (IDamageable t in Targets) Strike(t, Tuning.WhirlwindDamage);
        }
    }
}
