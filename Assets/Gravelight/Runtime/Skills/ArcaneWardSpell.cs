using Gravelight.Core;

namespace Gravelight.Skills
{
    /// <summary>Wizard: Arcane Ward. A shield that soaks up damage until it breaks or fades.</summary>
    public sealed class ArcaneWardSpell : WizardSpell
    {
        /// <inheritdoc />
        public override SkillId Id => SkillId.ArcaneWard;
        /// <inheritdoc />
        public override float ManaCost => Tuning != null ? Tuning.WardMana : 0f;
        /// <inheritdoc />
        protected override float CooldownSeconds => Tuning.WardCooldown;
        /// <inheritdoc />
        protected override bool Echoes => false;
        /// <inheritdoc />
        public override bool IsActive => Fighter != null && Fighter.Ward.IsActive;

        /// <inheritdoc />
        protected override void Perform() => Fighter.Ward.Raise(Tuning.WardAmount, Tuning.WardDuration);
    }
}
