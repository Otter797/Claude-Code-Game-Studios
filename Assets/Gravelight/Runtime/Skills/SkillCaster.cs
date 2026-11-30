using System;
using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>
    /// The player's class: swaps the melee weapon and its placeholder model, owns the mana pool
    /// (wizard) and the two skill slots, and casts them on Q and E.
    /// <example><code>
    /// caster.ApplyClass(roster.Find(PlayerClass.Rogue), new[] { SkillId.Vanish });
    /// </code></example>
    /// </summary>
    public sealed class SkillCaster : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private FighterController _fighter;
        [SerializeField] private Transform _viewModel;
        [SerializeField] private ClassRoster _roster;
        [SerializeField] private VanishConfig _vanish;
        [SerializeField] private BlinkConfig _blink;

        private readonly PlayerSkill[] _slots = new PlayerSkill[LoadoutRules.MaxSkills];
        private MaterialPropertyBlock _block;

        /// <summary>The class in use, or null before one is applied.</summary>
        public ClassConfig CurrentClass { get; private set; }
        /// <summary>Mana for spell classes, else null.</summary>
        public StaminaModel Mana { get; private set; }
        /// <summary>Skill slots (Q, E); entries may be null.</summary>
        public IReadOnlyList<PlayerSkill> Slots => _slots;
        /// <summary>The roster of classes.</summary>
        public ClassRoster Roster => _roster;
        /// <summary>Raised after a class is applied.</summary>
        public event Action<ClassConfig> OnClassApplied;
        /// <summary>Raised after a skill is used.</summary>
        public event Action<PlayerSkill> OnSkillCast;

        /// <summary>Wires dependencies (used by ArenaBuilder).</summary>
        public void Configure(FighterController fighter, Transform viewModel, ClassRoster roster, VanishConfig vanish, BlinkConfig blink)
        {
            _fighter = fighter;
            _viewModel = viewModel;
            _roster = roster;
            _vanish = vanish;
            _blink = blink;
        }

        /// <summary>True for skills that are built and can be equipped.</summary>
        public static bool IsBuilt(SkillId skill) => skill == SkillId.Vanish || skill == SkillId.Blink;

        /// <summary>Finds a slot holding a skill of type <typeparamref name="T"/>.</summary>
        public T Find<T>() where T : PlayerSkill
        {
            foreach (PlayerSkill s in _slots) if (s is T t) return t;
            return null;
        }

        /// <summary>Becomes <paramref name="config"/>: weapon, model, mana and skills (the class's defaults when null).</summary>
        public void ApplyClass(ClassConfig config, IEnumerable<SkillId> skills = null)
        {
            if (config == null || _fighter == null) return;
            CurrentClass = config;

            if (config.Weapon != null && _fighter.Sword != null) _fighter.Sword.SetWeapon(config.Weapon);
            ApplyVisual(config.Visual);
            Mana = config.UsesMana ? new StaminaModel(config.MaxMana, config.ManaRegenPerSecond, config.ManaRegenDelay) : null;

            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != null) Destroy(_slots[i]);
                _slots[i] = null;
            }
            List<SkillId> equip = LoadoutRules.EquipSkills(config.Class, skills ?? config.DefaultSkills, IsBuilt);
            for (int i = 0; i < equip.Count; i++) _slots[i] = AddSkill(equip[i]);

            OnClassApplied?.Invoke(config);
        }

        private PlayerSkill AddSkill(SkillId id)
        {
            PlayerSkill skill = null;
            switch (id)
            {
                case SkillId.Vanish:
                    var vanish = gameObject.AddComponent<VanishSkill>();
                    vanish.SetConfig(_vanish);
                    skill = vanish;
                    break;
                case SkillId.Blink:
                    var blink = gameObject.AddComponent<BlinkSkill>();
                    blink.SetConfig(_blink);
                    skill = blink;
                    break;
            }
            if (skill != null) skill.Bind(_fighter, this);
            return skill;
        }

        private void Start()
        {
            if (CurrentClass != null || _roster == null) return;
            ClassConfig fallback = _roster.Find(PlayerClass.Fighter);
            if (fallback != null) ApplyClass(fallback);
        }

        private void Update()
        {
            if (_fighter == null || _fighter.Health == null) return;
            Mana?.Tick(Time.deltaTime);
            if (_fighter.IsDead) return;

            FighterInputFrame input = _fighter.LastInput;
            if (input.SkillQPressed) Cast(0);
            if (input.SkillEPressed) Cast(1);
        }

        /// <summary>Uses the skill in <paramref name="slot"/> (0 = Q, 1 = E).</summary>
        public bool Cast(int slot)
        {
            if (slot < 0 || slot >= _slots.Length || _slots[slot] == null) return false;
            if (!_slots[slot].TryCast()) return false;
            OnSkillCast?.Invoke(_slots[slot]);
            return true;
        }

        private void ApplyVisual(WeaponVisual v)
        {
            if (_viewModel == null) return;
            _block ??= new MaterialPropertyBlock();
            Transform grip = _viewModel.Find("Grip");
            Transform guard = _viewModel.Find("Crossguard");
            Transform blade = _viewModel.Find("Blade");
            if (grip != null)
            {
                grip.localScale = new Vector3(0.035f, v.GripLength, 0.035f);
                grip.localPosition = new Vector3(0f, 0.02f - v.GripLength * 0.5f, 0f);
            }
            if (guard != null) guard.gameObject.SetActive(v.Crossguard);
            if (blade != null)
            {
                blade.localScale = new Vector3(v.BladeWidth, v.BladeLength, v.BladeThickness);
                blade.localPosition = new Vector3(0f, 0.06f + v.BladeLength * 0.5f, 0f);
            }
            foreach (Renderer r in _viewModel.GetComponentsInChildren<Renderer>(true))
            {
                r.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, v.Tint);
                _block.SetColor(ColorId, v.Tint);
                r.SetPropertyBlock(_block);
            }
        }
    }
}
