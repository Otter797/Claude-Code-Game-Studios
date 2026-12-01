using Gravelight.Core;

namespace Gravelight.Skills
{
    /// <summary>Ranger: Wolf Companion. A wolf fights beside you for a while.</summary>
    public sealed class WolfCompanionSkill : RangerSkill
    {
        /// <inheritdoc />
        public override SkillId Id => SkillId.WolfCompanion;
        /// <inheritdoc />
        protected override float CooldownSeconds => Tuning.WolfCooldown;
        /// <inheritdoc />
        protected override float StaminaCost => Tuning.WolfStamina;
        /// <inheritdoc />
        public override bool IsActive => LastWolf != null;
        /// <summary>The wolf summoned last (null once gone).</summary>
        public WolfCompanion LastWolf { get; private set; }

        /// <inheritdoc />
        protected override void Perform() => LastWolf = WolfCompanion.Summon(Fighter, Tuning);
    }
}
