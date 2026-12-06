using System.Collections;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Skills;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// Vanish and Blink in a fresh step-1 arena (no pillars): engaged bandits lose an invisible
    /// rogue and attacking reveals them; Blink stops short of a wall and costs mana.
    /// </summary>
    public class ClassSkillTests
    {
        private const float BlinkRange = 8f;
        private const float BlinkMana = 25f;
        private const float WallInnerZ = 12f;   // default ArenaConfig.RoomSize 24 x 24

        private ArenaRefs _arena;
        private ArenaConfigs _configs;
        private ClassConfig _rogue;
        private ClassConfig _wizard;
        private ScriptedFighterInput _input;

        [SetUp]
        public void SetUp()
        {
            _configs = new ArenaConfigs
            {
                Fighter = ScriptableObject.CreateInstance<FighterConfig>(),
                Longsword = ScriptableObject.CreateInstance<LongswordConfig>(),
                Bandit = ScriptableObject.CreateInstance<BanditConfig>(),
                Overwhelmed = ScriptableObject.CreateInstance<OverwhelmedConfig>(),
                Arena = ScriptableObject.CreateInstance<ArenaConfig>(),
                Hud = ScriptableObject.CreateInstance<HudConfig>(),
                Roster = ScriptableObject.CreateInstance<ClassRoster>(),
                Vanish = ScriptableObject.CreateInstance<VanishConfig>(),
                Blink = ScriptableObject.CreateInstance<BlinkConfig>(),
            };
            _configs.Fighter.MaxHealth = 100000f;
            _configs.Bandit.AttackCooldown = new Vector2(100f, 100f);
            _configs.Arena.Pillars = new Vector2[0];
            _configs.Blink.Range = BlinkRange;
            _configs.Blink.ManaCost = BlinkMana;

            _rogue = ScriptableObject.CreateInstance<ClassConfig>();
            _rogue.Class = PlayerClass.Rogue;
            _rogue.Weapon = _configs.Longsword;
            _rogue.DefaultSkills = new[] { SkillId.Vanish };
            _wizard = ScriptableObject.CreateInstance<ClassConfig>();
            _wizard.Class = PlayerClass.Wizard;
            _wizard.Weapon = _configs.Longsword;
            _wizard.UsesMana = true;
            _wizard.DefaultSkills = new[] { SkillId.Blink };
            _configs.Roster.Classes = new[] { _rogue, _wizard };
        }

        [TearDown]
        public void TearDown()
        {
            if (_arena?.Root != null) Object.Destroy(_arena.Root);
            foreach (Object o in new Object[]
                     {
                         _configs.Fighter, _configs.Longsword, _configs.Bandit, _configs.Overwhelmed, _configs.Arena,
                         _configs.Hud, _configs.Roster, _configs.Vanish, _configs.Blink, _rogue, _wizard,
                     })
                Object.Destroy(o);
        }

        private SkillCaster Build(Vector3 spawn, Vector3[] bandits, ClassConfig cls)
        {
            _configs.Arena.PlayerSpawn = spawn;
            _configs.Arena.BanditSpawns = bandits;
            _arena = ArenaBuilder.Build(_configs, default);
            _input = new ScriptedFighterInput();
            _arena.Player.SetInput(_input);
            _arena.Player.SetViewAngles(0f, 0f);
            var caster = _arena.Player.GetComponent<SkillCaster>();
            caster.ApplyClass(cls);
            return caster;
        }

        // A stand-in knife exported sideways: blade along -X with its flat side up, handle at +X, plus a sheath.
        private static GameObject SidewaysKnife()
        {
            var root = new GameObject("TestKnife");
            root.transform.position = new Vector3(500f, 500f, 500f);
            void Part(string name, Vector3 pos, Vector3 scale)
            {
                GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = name;
                p.transform.SetParent(root.transform, false);
                p.transform.localPosition = pos;
                p.transform.localScale = scale;
            }
            Part("blade_knife", new Vector3(-0.3f, 0f, 0f), new Vector3(1f, 0.02f, 0.15f));
            Part("handle_knife", new Vector3(0.45f, 0f, 0f), new Vector3(0.5f, 0.06f, 0.06f));
            Part("sheath_case", new Vector3(0f, 0f, 1f), new Vector3(1.2f, 0.1f, 0.2f));
            return root;
        }

        [UnityTest]
        public IEnumerator ClassWithItsOwnModel_HoldsIt_BladeUpFlatSideOn_AndTheSwordIsHidden()
        {
            GameObject knife = SidewaysKnife();
            _rogue.HeldModel = knife;
            _rogue.HeldParts = "_knife";
            _rogue.HeldLength = 0.32f;
            SkillCaster caster = Build(Vector3.zero, new[] { new Vector3(0f, 0f, 10f) }, _rogue);
            yield return null;

            Transform held = caster.HeldModel;
            Assert.IsNotNull(held, "the rogue holds its own model");
            Transform viewModel = held.parent;
            Assert.IsFalse(viewModel.Find("Blade").gameObject.activeSelf, "the shared sword is hidden");
            Bounds blade = HeldModel.Measure(viewModel, held.gameObject, "blade");
            Bounds handle = HeldModel.Measure(viewModel, held.gameObject, "handle");
            Bounds all = HeldModel.Measure(viewModel, held.gameObject);
            Assert.Greater(blade.center.y, handle.center.y + 0.05f, "the blade points up the view model from the handle");
            Assert.Less(blade.size.z, blade.size.x, "the flat of the blade faces the sides");
            Assert.AreEqual(0.32f, all.size.y, 0.01f, "sized to the held length");
            Assert.AreEqual(_rogue.HeldOffset.y, all.min.y, 0.01f, "the butt of the handle sits at the offset");
            foreach (Renderer r in held.GetComponentsInChildren<Renderer>(true))
                if (r.name.Contains("sheath")) Assert.IsFalse(r.gameObject.activeInHierarchy, "the sheath is left out");

            caster.ApplyClass(_wizard);
            yield return null;
            Assert.IsNull(caster.HeldModel, "a class without a model drops it");
            Assert.IsTrue(viewModel.Find("Blade").gameObject.activeSelf, "and shows the shared sword again");
            Object.Destroy(knife);
        }

        // A one-piece stand-in staff lying along +X with a knob at the -X end: no handle or blade parts.
        private static GameObject OnePieceStaff()
        {
            var root = new GameObject("TestStaff");
            root.transform.position = new Vector3(500f, 500f, 500f);
            GameObject rod = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rod.name = "Staff_0";
            rod.transform.SetParent(root.transform, false);
            rod.transform.localScale = new Vector3(2f, 0.05f, 0.05f);
            GameObject knob = GameObject.CreatePrimitive(PrimitiveType.Cube);
            knob.name = "Knob";
            knob.transform.SetParent(root.transform, false);
            knob.transform.localPosition = new Vector3(-0.95f, 0f, 0f);
            knob.transform.localScale = new Vector3(0.1f, 0.2f, 0.2f);
            return root;
        }

        [UnityTest]
        public IEnumerator OnePieceModel_StandsUpLengthways_HeldAtItsGripPoint_FlipTurnsItEndOverEnd()
        {
            GameObject staff = OnePieceStaff();
            _wizard.HeldModel = staff;
            _wizard.HeldLength = 1.5f;
            _wizard.HeldGripAt = 0.5f;
            _wizard.HeldFlip = false;
            SkillCaster caster = Build(Vector3.zero, new Vector3[0], _wizard);
            yield return null;

            Transform held = caster.HeldModel;
            Assert.IsNotNull(held, "the wizard holds its own model");
            Transform viewModel = held.parent;
            Bounds all = HeldModel.Measure(viewModel, held.gameObject);
            Assert.AreEqual(1.5f, all.size.y, 0.02f, "the long side stands up the view model, sized to the held length");
            Assert.Less(all.size.x, 0.3f, "and it is thin across");
            Assert.AreEqual(_wizard.HeldOffset.y, all.center.y, 0.02f, "gripped halfway up, its middle sits at the offset");
            float knobUnflipped = HeldModel.Measure(viewModel, held.gameObject, "Knob").center.y;

            _wizard.HeldFlip = true;
            caster.ApplyClass(_wizard);
            yield return null;
            float knobFlipped = HeldModel.Measure(viewModel, caster.HeldModel.gameObject, "Knob").center.y;
            Assert.Greater(Mathf.Abs(knobFlipped - knobUnflipped), 1f, "flipping turns the model end over end");
            Object.Destroy(staff);
        }

        [UnityTest]
        public IEnumerator Vanish_EngagedBandits_LoseThePlayer_AttackReveals()
        {
            SkillCaster caster = Build(Vector3.zero,
                new[] { new Vector3(-2f, 0f, 3f), new Vector3(0f, 0f, 3.5f), new Vector3(2f, 0f, 3f) }, _rogue);
            FighterController player = _arena.Player;
            float start = Time.time;
            while (player.EngagedCount < 3 && Time.time - start < 4f) yield return null;
            Assert.AreEqual(3, player.EngagedCount, "bandits should engage first");

            _input.PressSkill(0);
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(player.IsHidden);
            Assert.AreEqual(0, player.EngagedCount, "no bandit can engage an invisible rogue");

            var vanish = caster.Find<VanishSkill>();
            _input.PressAttack();
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(player.IsHidden, "attacking reveals");
            Assert.Greater(vanish.Cooldown.Remaining, 0f);
        }

        [UnityTest]
        public IEnumerator Blink_TowardWall_StopsShortOfIt_AndCostsMana()
        {
            SkillCaster caster = Build(new Vector3(0f, 0f, 7f), new Vector3[0], _wizard);
            yield return null;
            float manaBefore = caster.Mana.Current;

            _input.PressSkill(0);
            yield return null;
            yield return null;

            float z = _arena.Player.transform.position.z;
            float radius = _arena.Player.GetComponent<CharacterController>().radius;
            Assert.Less(z, WallInnerZ - radius, "the body must stay out of the wall");
            Assert.Greater(z, WallInnerZ - radius - 0.6f, "the blink should get close to the wall");
            Assert.AreEqual(manaBefore - BlinkMana, caster.Mana.Current, 1f);
        }

        [UnityTest]
        public IEnumerator Blink_ClearPath_TravelsFullRange()
        {
            Build(new Vector3(0f, 0f, -9f), new Vector3[0], _wizard);
            yield return null;
            _input.PressSkill(0);
            yield return null;
            yield return null;
            Assert.AreEqual(-9f + BlinkRange, _arena.Player.transform.position.z, 0.1f);
        }
    }
}
