using Gravelight.Core;
using Gravelight.Game;

namespace Gravelight.Skills
{
    /// <summary>Rogue: Caltrops. Scatters spikes at your feet; enemies crossing the patch are slowed.</summary>
    public sealed class CaltropsSkill : RogueSkill
    {
        /// <inheritdoc />
        public override SkillId Id => SkillId.Caltrops;
        /// <inheritdoc />
        protected override float CooldownSeconds => Tuning.CaltropsCooldown;
        /// <inheritdoc />
        protected override float StaminaCost => Tuning.CaltropsStamina;
        /// <summary>The last patch dropped.</summary>
        public GroundZone LastPatch { get; private set; }

        /// <inheritdoc />
        protected override void Perform() =>
            LastPatch = GroundZone.Spawn(ZoneKind.Caltrops, Ground(Fighter.transform.position), Tuning.CaltropsRadius,
                Tuning.CaltropsDuration, Tuning.CaltropsSlow, Tuning.CaltropsColor);
    }
}
