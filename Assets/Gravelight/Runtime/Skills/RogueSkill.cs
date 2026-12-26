using System.Collections.Generic;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>Base for the rogue's skills: gated by a cooldown and an optional check before casting.</summary>
    public abstract class RogueSkill : PlayerSkill
    {
        /// <summary>Tuning shared by the rogue's skills.</summary>
        protected RogueSkillsConfig Tuning { get; private set; }
        private CooldownTimer _cooldown;
        /// <summary>Reused target list.</summary>
        protected readonly List<IDamageable> Targets = new List<IDamageable>();

        /// <inheritdoc />
        public override CooldownTimer Cooldown => _cooldown;
        /// <summary>Seconds of cooldown from the tuning.</summary>
        protected abstract float CooldownSeconds { get; }

        /// <summary>Sets the tuning (before Bind).</summary>
        public void SetConfig(RogueSkillsConfig config) => Tuning = config;

        /// <inheritdoc />
        protected override void OnBound() => _cooldown = new CooldownTimer(CooldownSeconds);

        /// <inheritdoc />
        public override bool TryCast()
        {
            if (Tuning == null || _cooldown == null || !_cooldown.IsReady) return false;
            if (Fighter.IsDead || Fighter.IsStunned || Fighter.IsForcedMoving) return false;
            if (!Prepare()) return false;
            Perform();
            _cooldown.Start();
            return true;
        }

        /// <summary>Checks the skill can work right now (a target, a landing spot) before the cooldown starts.</summary>
        protected virtual bool Prepare() => true;

        /// <summary>The skill's effect.</summary>
        protected abstract void Perform();
    }
}
