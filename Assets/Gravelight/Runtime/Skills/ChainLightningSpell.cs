using System.Collections.Generic;
using Gravelight.Combat;
using Gravelight.Core;
using Gravelight.Enemies;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>
    /// Wizard: Chain Lightning. Strikes the enemy under the crosshair, then jumps to the nearest
    /// other enemy in reach, up to the target count, losing some damage per jump.
    /// </summary>
    public sealed class ChainLightningSpell : WizardSpell
    {
        // How long each stroke is seen, seconds.
        private const float StrokeSeconds = 0.25f;

        private readonly List<BanditAI> _bandits = new List<BanditAI>();
        private readonly List<(float x, float z)> _points = new List<(float x, float z)>();
        private BanditAI _first;

        /// <inheritdoc />
        public override SkillId Id => SkillId.ChainLightning;
        /// <inheritdoc />
        public override float ManaCost => Tuning != null ? Tuning.LightningMana : 0f;
        /// <inheritdoc />
        protected override float CooldownSeconds => Tuning.LightningCooldown;
        /// <summary>How many enemies the last cast hit.</summary>
        public int LastHits { get; private set; }

        /// <inheritdoc />
        protected override bool Prepare()
        {
            _first = null;
            Transform eyes = Fighter.Eyes;
            SkillTargets.Gather(eyes.position, Tuning.LightningRange, Fighter, Targets);
            float bestAngle = Tuning.LightningAimAngle;
            foreach (IDamageable d in Targets)
            {
                if (!(d is BanditAI bandit)) continue;
                Vector3 to = bandit.transform.position + Vector3.up * 1.1f - eyes.position;
                float angle = Vector3.Angle(eyes.forward, to);
                if (angle > bestAngle) continue;
                if (Physics.Raycast(eyes.position, to.normalized, out RaycastHit hit, to.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && hit.collider.GetComponentInParent<BanditAI>() == null)
                    continue;
                bestAngle = angle;
                _first = bandit;
            }
            return _first != null;
        }

        /// <inheritdoc />
        protected override void Perform()
        {
            // Everyone in reach of a chain from the first target.
            _bandits.Clear();
            _points.Clear();
            float reach = Tuning.LightningJumpRadius * Mathf.Max(1, Tuning.LightningTargets);
            SkillTargets.Gather(_first.transform.position, reach, Fighter, Targets);
            _bandits.Add(_first);
            foreach (IDamageable d in Targets)
                if (d is BanditAI b && b != _first) _bandits.Add(b);
            foreach (BanditAI b in _bandits) _points.Add((b.transform.position.x, b.transform.position.z));

            List<int> order = ChainMath.Chain(_points, 0, Tuning.LightningTargets, Tuning.LightningJumpRadius);
            // Out of the head of the staff, or out of the hand when none is shown.
            Vector3 from = Game.HeldModel.TryHead(Fighter.Eyes, out Transform staff, out Vector3 head)
                ? staff.TransformPoint(head)
                : Fighter.Eyes.position + Fighter.Eyes.forward * 0.5f - Vector3.up * 0.2f;
            for (int i = 0; i < order.Count; i++)
            {
                BanditAI target = _bandits[order[i]];
                Vector3 to = target.transform.position + Vector3.up * 1.1f;
                if (!Game.SpellGlow.Lightning(from, to, Tuning.LightningColor, StrokeSeconds, i == 0 ? staff : null)) SpellFx.Bolt(from, to, Tuning.LightningColor, StrokeSeconds);
                float damage = ChainMath.DamageAt(SpellDamage(Tuning.LightningDamage), i, Tuning.LightningFalloff);
                target.ReceiveHit(new Hit(damage, Fighter.transform.position, Fighter.gameObject, DamageKind.Lightning));
                from = to;
            }
            LastHits = order.Count;
        }
    }
}
