using System.Collections.Generic;
using Gravelight.Combat;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>Fighter: Iron Stance. Blocks every hit from any side for a few seconds and reflects part of it.</summary>
    public sealed class IronStanceSkill : FighterSkill
    {
        /// <inheritdoc />
        public override SkillId Id => SkillId.IronStance;
        /// <inheritdoc />
        protected override float CooldownSeconds => Tuning.IronStanceCooldown;
        /// <inheritdoc />
        protected override float StaminaCost => 0f;
        /// <inheritdoc />
        public override bool IsActive => Fighter != null && Fighter.IsIronStance;

        /// <inheritdoc />
        protected override void Perform() =>
            Fighter.StartIronStance(Tuning.IronStanceDuration, Tuning.IronStanceReflect, Tuning.IronStanceMoveMultiplier);
    }
}
