using Gravelight.Core;
using Gravelight.Enemies;

namespace Gravelight.Skills
{
    /// <summary>Ranger: Hunter's Mark. The enemy under the crosshair takes more damage and shows through walls for a while.</summary>
    public sealed class HuntersMarkSkill : RangerSkill
    {
        private BanditAI _target;

        /// <inheritdoc />
        public override SkillId Id => SkillId.HuntersMark;
        /// <inheritdoc />
        protected override float CooldownSeconds => Tuning.MarkCooldown;
        /// <inheritdoc />
        protected override float StaminaCost => Tuning.MarkStamina;
        /// <summary>The bandit marked last.</summary>
        public BanditAI LastTarget { get; private set; }

        /// <inheritdoc />
        protected override bool Prepare()
        {
            _target = AimedBandit(Tuning.MarkRange, Tuning.MarkAimAngle);
            return _target != null;
        }

        /// <inheritdoc />
        protected override void Perform()
        {
            _target.Mark(Tuning.MarkDuration, Tuning.MarkDamageTaken);
            LastTarget = _target;
        }
    }
}
