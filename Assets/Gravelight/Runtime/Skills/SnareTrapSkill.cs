using Gravelight.Core;

namespace Gravelight.Skills
{
    /// <summary>Ranger: Snare Trap. Sets a snare at your feet that roots the first enemy to step in it.</summary>
    public sealed class SnareTrapSkill : RangerSkill
    {
        /// <inheritdoc />
        public override SkillId Id => SkillId.SnareTrap;
        /// <inheritdoc />
        protected override float CooldownSeconds => Tuning.SnareCooldown;
        /// <inheritdoc />
        protected override float StaminaCost => Tuning.SnareStamina;
        /// <summary>The last snare set.</summary>
        public SnareTrap LastTrap { get; private set; }

        /// <inheritdoc />
        protected override void Perform() =>
            LastTrap = SnareTrap.Place(Ground(Fighter.transform.position), Tuning.SnareRadius, Tuning.SnareRoot, Tuning.SnareLifetime);
    }
}
