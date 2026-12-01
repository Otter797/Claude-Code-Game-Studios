using System.Collections;
using System.Collections.Generic;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>
    /// Base for the wizard's spells: mana (Blood Magic can pay the rest in health), a cooldown,
    /// spell damage from Elemental Attunement, and Spell Echo's chance to cast a damage spell again.
    /// </summary>
    public abstract class WizardSpell : PlayerSkill
    {
        /// <summary>Tuning shared by the spells.</summary>
        protected WizardSpellsConfig Tuning { get; private set; }
        private CooldownTimer _cooldown;
        /// <summary>Reused target list.</summary>
        protected readonly List<IDamageable> Targets = new List<IDamageable>();

        /// <inheritdoc />
        public override CooldownTimer Cooldown => _cooldown;
        /// <summary>Seconds of cooldown from the tuning.</summary>
        protected abstract float CooldownSeconds { get; }
        /// <summary>True for spells that Spell Echo can repeat.</summary>
        protected virtual bool Echoes => true;
        /// <summary>Times this spell has echoed (for tests and the demo).</summary>
        public int EchoCount { get; private set; }

        /// <summary>Sets the tuning (before Bind).</summary>
        public void SetConfig(WizardSpellsConfig config) => Tuning = config;

        /// <inheritdoc />
        protected override void OnBound() => _cooldown = new CooldownTimer(CooldownSeconds);

        /// <inheritdoc />
        public override bool TryCast()
        {
            if (Tuning == null || _cooldown == null || !_cooldown.IsReady) return false;
            if (Fighter.IsDead || Fighter.IsStunned || Fighter.IsDodging || Fighter.IsForcedMoving) return false;
            if (!Prepare()) return false;
            if (!Caster.TrySpendMana(ManaCost)) return false;
            Perform();
            _cooldown.Start();
            float echo = Fighter.Modifiers.SpellEchoChance;
            if (Echoes && echo > 0f && Random.value < echo) StartCoroutine(Echo());
            return true;
        }

        private IEnumerator Echo()
        {
            yield return new WaitForSeconds(Tuning.EchoDelay);
            if (Fighter == null || Fighter.IsDead || !Prepare()) yield break;
            EchoCount++;
            Perform();
        }

        /// <summary>Checks the spell can work right now (a target) before anything is paid.</summary>
        protected virtual bool Prepare() => true;

        /// <summary>The spell's effect.</summary>
        protected abstract void Perform();

        /// <summary>Spell damage after Elemental Attunement.</summary>
        protected float SpellDamage(float damage) => damage * Fighter.Modifiers.SpellDamage;
    }
}
