using Gravelight.Core;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>Ranger: Disengage. Leaps backwards, then looses an arrow at full draw (with a bow and arrows).</summary>
    public sealed class DisengageSkill : RangerSkill
    {
        private bool _leaping;

        /// <inheritdoc />
        public override SkillId Id => SkillId.Disengage;
        /// <inheritdoc />
        protected override float CooldownSeconds => Tuning.DisengageCooldown;
        /// <inheritdoc />
        protected override float StaminaCost => Tuning.DisengageStamina;
        /// <inheritdoc />
        public override bool IsActive => _leaping;
        /// <summary>True when the last leap ended with an arrow loosed.</summary>
        public bool LastShotLoosed { get; private set; }

        /// <inheritdoc />
        protected override void Perform()
        {
            Vector3 back = -Fighter.transform.forward;
            back.y = 0f;
            Fighter.ForceMove(back.normalized * Tuning.DisengageSpeed, Tuning.DisengageDistance / Tuning.DisengageSpeed);
            _leaping = true;
            LastShotLoosed = false;
        }

        /// <inheritdoc />
        protected override void Update()
        {
            base.Update();
            if (!_leaping || Fighter.IsForcedMoving) return;
            _leaping = false;
            var bow = Fighter.GetComponent<RangedAttack>();
            if (bow != null && bow.enabled) LastShotLoosed = bow.LooseNow(Tuning.DisengageShotDraw);
        }
    }
}
