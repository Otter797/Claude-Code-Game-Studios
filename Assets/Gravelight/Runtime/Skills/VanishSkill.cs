using System;
using Gravelight.Config;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>
    /// Rogue: Vanish. Invisible with no time limit; enemies cannot see the rogue, so they lose
    /// track, stop counting as engaged and drift back to their posts. Swinging a weapon or
    /// taking loot reveals the rogue and starts the cooldown. Pressing the key again also ends it.
    /// </summary>
    public sealed class VanishSkill : PlayerSkill
    {
        [SerializeField] private VanishConfig _config;
        private VanishModel _model;

        /// <summary>Raised when the rogue is revealed, with the reason.</summary>
        public event Action<RevealReason> OnRevealed;

        /// <inheritdoc />
        public override SkillId Id => SkillId.Vanish;
        /// <inheritdoc />
        public override CooldownTimer Cooldown => _model?.Cooldown;
        /// <inheritdoc />
        public override bool IsActive => _model != null && _model.IsHidden;

        /// <summary>Sets the tuning (before Bind).</summary>
        public void SetConfig(VanishConfig config) => _config = config;

        /// <summary>The tuning in use.</summary>
        public VanishConfig Config => _config;

        /// <inheritdoc />
        protected override void OnBound()
        {
            _model = new VanishModel(_config != null ? _config.Cooldown : 20f);
            if (Fighter.Sword != null) Fighter.Sword.OnSwingStarted += HandleSwing;
            Fighter.OnLooted += HandleLooted;
        }

        /// <inheritdoc />
        public override bool TryCast()
        {
            if (_model == null || Fighter.IsDead) return false;
            if (_model.IsHidden) return Reveal(RevealReason.Manual);
            if (!_model.TryCast()) return false;
            Fighter.IsHidden = true;
            return true;
        }

        /// <summary>Ends the invisibility (attack, loot, or manual).</summary>
        public bool Reveal(RevealReason reason)
        {
            if (_model == null || !_model.Reveal(reason)) return false;
            Fighter.IsHidden = false;
            OnRevealed?.Invoke(reason);
            return true;
        }

        /// <inheritdoc />
        protected override void Update() => _model?.Tick(Time.deltaTime);

        private void HandleSwing(int step)
        {
            // Ambusher: the swing that breaks Vanish (and any hit within a moment) hits harder.
            if (Reveal(RevealReason.Attacked)) Fighter.ArmAmbush(1.2f);
        }

        private void HandleLooted() => Reveal(RevealReason.Looted);

        private void OnDestroy()
        {
            if (Fighter == null) return;
            if (Fighter.Sword != null) Fighter.Sword.OnSwingStarted -= HandleSwing;
            Fighter.OnLooted -= HandleLooted;
            if (IsActive) Fighter.IsHidden = false;
        }
    }
}
