using System.Collections.Generic;
using Gravelight.Combat;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>Fighter: Battle Cry. Nearby enemies at low health flee for a few seconds.</summary>
    public sealed class BattleCrySkill : FighterSkill
    {
        /// <inheritdoc />
        public override SkillId Id => SkillId.BattleCry;
        /// <inheritdoc />
        protected override float CooldownSeconds => Tuning.BattleCryCooldown;
        /// <inheritdoc />
        protected override float StaminaCost => Tuning.BattleCryStamina;

        /// <summary>How many enemies fled from the last cry.</summary>
        public int LastFled { get; private set; }

        /// <inheritdoc />
        protected override void Perform()
        {
            LastFled = 0;
            SkillTargets.Gather(Fighter.transform.position + Vector3.up, Tuning.BattleCryRadius, Fighter, Targets);
            foreach (IDamageable t in Targets)
            {
                BanditAI bandit = SkillTargets.AsBandit(t);
                if (bandit == null || bandit.HealthFraction > Tuning.BattleCryWeakHealth) continue;
                bandit.Flee(Tuning.BattleCryFleeTime, Fighter.transform.position);
                LastFled++;
            }
        }
    }
}
