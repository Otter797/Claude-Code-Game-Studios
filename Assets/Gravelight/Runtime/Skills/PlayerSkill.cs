using Gravelight.Core;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>
    /// A class skill in one of the two raid slots (Q, E). Added to the player by
    /// <see cref="SkillCaster.ApplyClass"/>; subclasses implement <see cref="TryCast"/>.
    /// </summary>
    public abstract class PlayerSkill : MonoBehaviour
    {
        /// <summary>The player this skill belongs to.</summary>
        protected FighterController Fighter { get; private set; }
        /// <summary>The caster (mana, other slot).</summary>
        protected SkillCaster Caster { get; private set; }

        /// <summary>Which skill this is.</summary>
        public abstract SkillId Id { get; }
        /// <summary>The cooldown shown on the HUD.</summary>
        public abstract CooldownTimer Cooldown { get; }
        /// <summary>True while the skill's effect lasts (Vanish's invisibility).</summary>
        public virtual bool IsActive => false;
        /// <summary>Mana per cast (0 for classes without mana).</summary>
        public virtual float ManaCost => 0f;
        /// <summary>Name shown on the HUD.</summary>
        public string DisplayName => ClassKits.DisplayName(Id);

        /// <summary>Called once by the caster before use.</summary>
        public void Bind(FighterController fighter, SkillCaster caster)
        {
            Fighter = fighter;
            Caster = caster;
            OnBound();
        }

        /// <summary>Subclass setup after <see cref="Fighter"/> and <see cref="Caster"/> are set.</summary>
        protected virtual void OnBound() { }

        /// <summary>Uses the skill.</summary>
        /// <returns>True when something happened (cast, or toggled off).</returns>
        public abstract bool TryCast();

        /// <summary>Counts the cooldown down.</summary>
        protected virtual void Update() => Cooldown?.Tick(Time.deltaTime);

        /// <summary>The floor under <paramref name="point"/>, not the head of whoever stands there (or the point at height 0 when there is none).</summary>
        protected static Vector3 Ground(Vector3 point) =>
            Enemies.BloodFx.Solid(point + Vector3.up * 0.5f, Vector3.down, 40f, out RaycastHit floor) ? floor.point : new Vector3(point.x, 0f, point.z);
    }
}
