using System.Collections.Generic;
using Gravelight.Combat;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>Base for the fighter's stamina skills: a cooldown and a stamina cost.</summary>
    public abstract class FighterSkill : PlayerSkill
    {
        /// <summary>Tuning shared by the five skills.</summary>
        protected Config.FighterSkillsConfig Tuning { get; private set; }
        private CooldownTimer _cooldown;
        /// <summary>Reused target list.</summary>
        protected readonly List<IDamageable> Targets = new List<IDamageable>();

        /// <inheritdoc />
        public override CooldownTimer Cooldown => _cooldown;

        /// <summary>Seconds of cooldown from the tuning.</summary>
        protected abstract float CooldownSeconds { get; }
        /// <summary>Stamina spent per use.</summary>
        protected abstract float StaminaCost { get; }

        /// <summary>Sets the tuning (before Bind).</summary>
        public void SetConfig(Config.FighterSkillsConfig config) => Tuning = config;

        /// <inheritdoc />
        protected override void OnBound() => _cooldown = new CooldownTimer(CooldownSeconds);

        /// <inheritdoc />
        public override bool TryCast()
        {
            if (Tuning == null || _cooldown == null || !_cooldown.IsReady) return false;
            if (Fighter.IsDead || Fighter.IsStunned || Fighter.IsDodging || Fighter.IsForcedMoving) return false;
            if (StaminaCost > 0f && !Fighter.Stamina.TrySpend(StaminaCost)) return false;
            Perform();
            _cooldown.Start();
            return true;
        }

        /// <summary>The skill's effect.</summary>
        protected abstract void Perform();

        /// <summary>Damage after perks.</summary>
        protected float Scaled(float damage) => damage * Fighter.Modifiers.DamageDealt;

        /// <summary>Strikes <paramref name="target"/> from the player.</summary>
        protected DamageResult Strike(IDamageable target, float damage) =>
            target.ReceiveHit(new Hit(Scaled(damage), Fighter.transform.position, Fighter.gameObject));
    }
}
