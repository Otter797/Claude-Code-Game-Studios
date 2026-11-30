using System;
using Gravelight.Config;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>
    /// Wizard: Blink. Teleports up to BlinkConfig.Range along the view direction (flattened to
    /// the floor), stopping short of the first wall, pillar or body in the way. Costs mana.
    /// </summary>
    public sealed class BlinkSkill : PlayerSkill
    {
        [SerializeField] private BlinkConfig _config;
        private CooldownTimer _cooldown;
        private CharacterController _controller;

        /// <summary>Raised after a blink with the start and end positions.</summary>
        public event Action<Vector3, Vector3> OnBlinked;

        /// <inheritdoc />
        public override SkillId Id => SkillId.Blink;
        /// <inheritdoc />
        public override CooldownTimer Cooldown => _cooldown;
        /// <inheritdoc />
        public override float ManaCost => _config != null ? _config.ManaCost : 0f;
        /// <summary>The tuning in use.</summary>
        public BlinkConfig Config => _config;

        /// <summary>Sets the tuning (before Bind).</summary>
        public void SetConfig(BlinkConfig config) => _config = config;

        /// <inheritdoc />
        protected override void OnBound()
        {
            _cooldown = new CooldownTimer(_config != null ? _config.Cooldown : 5f);
            _controller = Fighter.GetComponent<CharacterController>();
        }

        /// <summary>How far a blink from here along <paramref name="direction"/> would go.</summary>
        public float PlanDistance(Vector3 direction)
        {
            float range = _config != null ? _config.Range : 8f;
            float clearance = _config != null ? _config.WallClearance : 0.2f;
            if (_controller == null || direction.sqrMagnitude < 0.0001f) return 0f;

            float radius = _controller.radius;
            Vector3 centre = Fighter.transform.position + _controller.center;
            float half = Mathf.Max(0f, _controller.height * 0.5f - radius);
            // Lift the bottom sphere a little so the cast does not scrape the floor.
            Vector3 top = centre + Vector3.up * half;
            Vector3 bottom = centre - Vector3.up * (half - 0.15f);
            bool blocked = Physics.CapsuleCast(top, bottom, radius * 0.95f, direction, out RaycastHit hit, range,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            return BlinkMath.Distance(range, blocked, blocked ? hit.distance : 0f, clearance);
        }

        /// <inheritdoc />
        public override bool TryCast()
        {
            if (_cooldown == null || !_cooldown.IsReady || Fighter.IsDead || Fighter.IsStunned) return false;

            Vector3 forward = Fighter.Eyes != null ? Fighter.Eyes.forward : Fighter.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) forward = Fighter.transform.forward;
            forward.Normalize();

            float distance = PlanDistance(forward);
            if (distance < 0.3f) return false;
            if (Caster.Mana != null && !Caster.Mana.TrySpendFull(ManaCost)) return false;

            Vector3 from = Fighter.transform.position;
            Vector3 to = from + forward * distance;
            if (_controller != null) _controller.enabled = false;
            Fighter.transform.position = to;
            if (_controller != null) _controller.enabled = true;
            _cooldown.Start();
            OnBlinked?.Invoke(from, to);
            return true;
        }
    }
}
