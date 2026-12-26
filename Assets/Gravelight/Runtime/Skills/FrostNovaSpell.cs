using Gravelight.Combat;
using Gravelight.Core;
using Gravelight.Enemies;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>Wizard: Frost Nova. Damages and freezes everything next to the wizard.</summary>
    public sealed class FrostNovaSpell : WizardSpell
    {
        /// <inheritdoc />
        public override SkillId Id => SkillId.FrostNova;
        /// <inheritdoc />
        public override float ManaCost => Tuning != null ? Tuning.FrostMana : 0f;
        /// <inheritdoc />
        protected override float CooldownSeconds => Tuning.FrostCooldown;
        /// <summary>How many enemies the last nova froze.</summary>
        public int LastFrozen { get; private set; }

        /// <inheritdoc />
        protected override void Perform()
        {
            Vector3 centre = Fighter.transform.position + Vector3.up;
            SkillTargets.Gather(centre, Tuning.FrostRadius, Fighter, Targets);
            LastFrozen = 0;
            foreach (IDamageable t in Targets)
            {
                t.ReceiveHit(new Hit(SpellDamage(Tuning.FrostDamage), Fighter.transform.position, Fighter.gameObject, DamageKind.Frost));
                if (t is BanditAI bandit && !bandit.IsDead)
                {
                    bandit.Freeze(Tuning.FrostFreeze);
                    LastFrozen++;
                }
            }
            if (!IceRing.Rise(Fighter.transform.position, Tuning.FrostRadius, Tuning.FrostColor)) SpellFx.Burst(centre, Tuning.FrostRadius, Tuning.FrostColor, 0.3f);
        }
    }
}
