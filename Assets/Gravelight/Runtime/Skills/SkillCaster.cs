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
        [SerializeField] private FighterSkillsConfig _fighterSkills;
        [SerializeField] private PerkConfig _perks;
        [SerializeField] private RogueSkillsConfig _rogueSkills;
        [SerializeField] private WizardSpellsConfig _wizardSpells;
        [SerializeField] private RangerSkillsConfig _rangerSkills;

        /// <summary>The ranger's skill tuning (for demos and evidence).</summary>
        public RangerSkillsConfig RangerSkills => _rangerSkills;

        private readonly PlayerSkill[] _slots = new PlayerSkill[LoadoutRules.MaxSkills];
        private MaterialPropertyBlock _block;
        private Transform _held;
        private Transform _standIn;
        private GameObject _gloved;
        // The shared sword on the view model (ArenaBuilder): the prop longsword, or the greybox parts.
        private static readonly string[] SwordParts = { "LongswordModel", "Grip", "Crossguard", "Blade" };

        /// <summary>The class in use, or null before one is applied.</summary>
        public ClassConfig CurrentClass { get; private set; }
        /// <summary>The arms that the player sees as their own: in the gloves that are worn, else as the class has them. Null = none are seen.</summary>
        public GameObject Arms => _gloved != null ? _gloved : CurrentClass != null ? CurrentClass.Arms : null;
        /// <summary>Mana for spell classes, else null.</summary>
        public ResourcePool Mana { get; private set; }
        /// <summary>Skill slots (Q, E); entries may be null.</summary>
        public IReadOnlyList<PlayerSkill> Slots => _slots;
        /// <summary>Perks equipped for this raid.</summary>
        public IReadOnlyList<PerkId> Perks => _equippedPerks;
        private readonly List<PerkId> _equippedPerks = new List<PerkId>();

        /// <summary>The roster of classes.</summary>
        public ClassRoster Roster => _roster;
        /// <summary>Raised after a class is applied.</summary>
        public event Action<ClassConfig> OnClassApplied;
        /// <summary>Raised after a skill is used.</summary>
        public event Action<PlayerSkill> OnSkillCast;

        /// <summary>Wires dependencies (used by ArenaBuilder).</summary>
        public void Configure(FighterController fighter, Transform viewModel, ClassRoster roster, VanishConfig vanish, BlinkConfig blink,
            FighterSkillsConfig fighterSkills = null, PerkConfig perks = null, RogueSkillsConfig rogueSkills = null,
            WizardSpellsConfig wizardSpells = null, RangerSkillsConfig rangerSkills = null)
        {
            _rangerSkills = rangerSkills;
            _wizardSpells = wizardSpells;
            _rogueSkills = rogueSkills;
            _fighterSkills = fighterSkills;
            _perks = perks;
            _fighter = fighter;
            _viewModel = viewModel;
            _roster = roster;
            _vanish = vanish;
            _blink = blink;
        }

        /// <summary>True for skills that are built and can be equipped.</summary>
        public static bool IsBuilt(SkillId skill)
        {
            switch (skill)
            {
                case SkillId.Vanish:
                case SkillId.Blink:
                case SkillId.ShieldBash:
                case SkillId.WhirlwindCleave:
                case SkillId.Charge:
                case SkillId.IronStance:
                case SkillId.BattleCry:
                case SkillId.Shadowstep:
                case SkillId.SmokeBomb:
                case SkillId.PoisonedBlades:
                case SkillId.Caltrops:
                case SkillId.Fireball:
                case SkillId.FrostNova:
                case SkillId.ChainLightning:
                case SkillId.ArcaneWard:
                case SkillId.Volley:
                case SkillId.HuntersMark:
                case SkillId.SnareTrap:
                case SkillId.WolfCompanion:
                case SkillId.Disengage:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>True for perks that are built and can be equipped.</summary>
        public static bool IsBuilt(PerkId perk)
        {
            switch (perk)
            {
                case PerkId.SecondWind:
                case PerkId.HeavyHitter:
                case PerkId.ThickHide:
                case PerkId.Relentless:
                case PerkId.Bulwark:
                case PerkId.Backstab:
                case PerkId.Ambusher:
                case PerkId.LightFingers:
                case PerkId.FleetFoot:
                case PerkId.EscapeArtist:
                case PerkId.ManaFont:
                case PerkId.BloodMagic:
                case PerkId.ElementalAttunement:
                case PerkId.SpellEcho:
                case PerkId.ArcaneSight:
                case PerkId.EagleEye:
                case PerkId.Scavenger:
                case PerkId.Tracker:
                case PerkId.LightStep:
                case PerkId.SteadyAim:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>The perks actually equipped from <paramref name="wanted"/>: the class's own, built, at most two.</summary>
        public static List<PerkId> EquipPerks(PlayerClass playerClass, IEnumerable<PerkId> wanted)
        {
            var picker = new LoadoutPicker<PerkId>(LoadoutRules.MaxPerks);
            picker.Set(wanted, p => p != PerkId.None && ClassKits.Owns(playerClass, p) && IsBuilt(p));
            return new List<PerkId>(picker.Chosen);
        }

        /// <summary>
        /// Spends mana for a spell. With Blood Magic, a spell short of mana takes the rest from health
        /// (never the last point of it).
        /// </summary>
        public bool TrySpendMana(float cost)
        {
            if (Mana == null || cost <= 0f) return true;
            if (Mana.TrySpend(cost)) return true;
            if (!_fighter.Modifiers.BloodMagic) return false;
            float deficit = cost - Mana.Current;
            if (_fighter.Health.Current <= deficit + 1f) return false;
            Mana.Drain(Mana.Current);
            _fighter.Health.TakeDamage(deficit);
            return true;
        }

        /// <summary>Finds a slot holding a skill of type <typeparamref name="T"/>.</summary>
        public T Find<T>() where T : PlayerSkill
        {
            foreach (PlayerSkill s in _slots) if (s is T t) return t;
            return null;
        }

        /// <summary>
        /// Becomes <paramref name="config"/>: weapon, model, perks, mana and skills (the class's defaults
        /// where <paramref name="skills"/> or <paramref name="perks"/> is null).
        /// </summary>
        public void ApplyClass(ClassConfig config, IEnumerable<SkillId> skills = null, IEnumerable<PerkId> perks = null)
        {
            if (config == null || _fighter == null) return;
            CurrentClass = config;

            if (config.Weapon != null && _fighter.Sword != null) _fighter.Sword.SetWeapon(config.Weapon);
            // A bow class shoots instead of swinging, and aims instead of blocking.
            var ranged = _fighter.GetComponent<RangedAttack>();
            bool bow = config.Bow != null && ranged != null;
            if (ranged != null)
            {
                if (bow) ranged.Configure(config.Bow, _fighter, _fighter.GetComponentInChildren<Camera>(), _viewModel);
                ranged.ManaSource = TrySpendMana;
                ranged.enabled = bow;
            }
            if (_fighter.Sword != null) _fighter.Sword.enabled = !bow;
            _fighter.BlockAllowed = !bow;
            // Where the weapon rests on screen: a short one is lifted, so more than its tip shows. A shooting
            // weapon is put there now, squarely, since nothing else moves it back from a swing or a block.
            if (_fighter.Sword != null) _fighter.Sword.SetRestRaise(config.Held.Raise);
            if (bow && _viewModel != null)
            {
                _viewModel.localRotation = config.Held.Aimed ? Quaternion.identity : LongswordAttack.RestRotation;   // what is aimed is put in the hand level
                ranged.SetViewHome(LongswordAttack.RestPosition(config.Held.Raise));
            }
            ApplyVisual(config.Visual);
            ApplyHeldModel(config);
            if (!TryGetComponent(out WeaponView view)) view = gameObject.AddComponent<WeaponView>();
            view.Show(config, _fighter, _viewModel, _held != null ? _held : _standIn, Arms);   // takes the second of a pair away to the other hand
            if (_fighter.Sword != null) _fighter.Sword.FitBladeToModel();   // the drawn weapon is the hitbox

            _equippedPerks.Clear();
            _equippedPerks.AddRange(EquipPerks(config.Class, perks ?? config.DefaultPerks));
            PerkTuningValues values = _perks != null ? _perks.ToValues() : PerkTuningValues.Defaults;
            PerkModifiers mods = PerkModifiers.From(_equippedPerks, values);
            _fighter.Modifiers = mods;

            Mana = config.UsesMana
                ? new ResourcePool(config.MaxMana * mods.ManaMax, config.ManaRegenPerSecond * mods.ManaRegen, config.ManaRegenDelay)
                : null;

            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != null) Destroy(_slots[i]);
                _slots[i] = null;
            }
            List<SkillId> equip = LoadoutRules.EquipSkills(config.Class, skills ?? config.DefaultSkills, IsBuilt);
            for (int i = 0; i < equip.Count; i++) _slots[i] = AddSkill(equip[i]);

            OnClassApplied?.Invoke(config);
        }

        /// <summary>Shows the player's arms in gloves, whatever the class; null = as the class has them.</summary>
        public void Wear(GameObject gloved)
        {
            if (gloved == _gloved) return;
            _gloved = gloved;
            if (CurrentClass != null && TryGetComponent(out WeaponView view)) view.ChangeArms(Arms);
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
                case SkillId.ShieldBash: skill = AddFighterSkill<ShieldBashSkill>(); break;
                case SkillId.WhirlwindCleave: skill = AddFighterSkill<WhirlwindSkill>(); break;
                case SkillId.Charge: skill = AddFighterSkill<ChargeSkill>(); break;
                case SkillId.IronStance: skill = AddFighterSkill<IronStanceSkill>(); break;
                case SkillId.BattleCry: skill = AddFighterSkill<BattleCrySkill>(); break;
                case SkillId.Shadowstep: skill = AddRogueSkill<ShadowstepSkill>(); break;
                case SkillId.SmokeBomb: skill = AddRogueSkill<SmokeBombSkill>(); break;
                case SkillId.PoisonedBlades: skill = AddRogueSkill<PoisonedBladesSkill>(); break;
                case SkillId.Caltrops: skill = AddRogueSkill<CaltropsSkill>(); break;
                case SkillId.Fireball: skill = AddSpell<FireballSpell>(); break;
                case SkillId.FrostNova: skill = AddSpell<FrostNovaSpell>(); break;
                case SkillId.ChainLightning: skill = AddSpell<ChainLightningSpell>(); break;
                case SkillId.ArcaneWard: skill = AddSpell<ArcaneWardSpell>(); break;
                case SkillId.Volley: skill = AddRangerSkill<VolleySkill>(); break;
                case SkillId.HuntersMark: skill = AddRangerSkill<HuntersMarkSkill>(); break;
                case SkillId.SnareTrap: skill = AddRangerSkill<SnareTrapSkill>(); break;
                case SkillId.WolfCompanion: skill = AddRangerSkill<WolfCompanionSkill>(); break;
                case SkillId.Disengage: skill = AddRangerSkill<DisengageSkill>(); break;
            }
            if (skill != null) skill.Bind(_fighter, this);
            return skill;
        }

        private T AddFighterSkill<T>() where T : FighterSkill
        {
            var skill = gameObject.AddComponent<T>();
            skill.SetConfig(_fighterSkills);
            return skill;
        }

        private T AddRangerSkill<T>() where T : RangerSkill
        {
            var skill = gameObject.AddComponent<T>();
            skill.SetConfig(_rangerSkills);
            return skill;
        }

        private T AddSpell<T>() where T : WizardSpell
        {
            var spell = gameObject.AddComponent<T>();
            spell.SetConfig(_wizardSpells);
            return spell;
        }

        private T AddRogueSkill<T>() where T : RogueSkill
        {
            var skill = gameObject.AddComponent<T>();
            skill.SetConfig(_rogueSkills);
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

        /// <summary>The class's own first-person model when it has one (the rogue's knife), else null.</summary>
        public Transform HeldModel => _held;
        /// <summary>The stand-in built for a weapon with no model yet, else null.</summary>
        public Transform StandIn => _standIn;

        // A class with its own model holds it; the shared longsword and greybox parts are hidden meanwhile.
        private void ApplyHeldModel(ClassConfig config)
        {
            if (_viewModel == null) return;
            if (_held != null)
            {
                _held.gameObject.SetActive(false);
                Destroy(_held.gameObject);
                _held = null;
            }
            if (_standIn != null)
            {
                _standIn.gameObject.SetActive(false);
                Destroy(_standIn.gameObject);
                _standIn = null;
            }
            bool own = config.HeldModel != null;
            bool standIn = !own && config.Visual.StandIn;
            foreach (string part in SwordParts)
            {
                Transform t = _viewModel.Find(part);
                if (t != null) t.gameObject.SetActive(!own && !standIn);
            }
            if (standIn) _standIn = Game.WeaponStandIn.Build(config.Visual, _viewModel);
            if (own) _held = Game.HeldModel.Show(config, _viewModel);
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
