using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Skills;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// An arena for the tests of what is shot and cast: a player who faces +Z from the middle, enemies that stand still, the
    /// game's own weapon settings and effects library. All of it, and every effect that is left, is gone after each test.
    /// </summary>
    public abstract class EffectStage
    {
        protected const string Config = "Assets/Gravelight/Config/";
        /// <summary>How far ahead of the player <see cref="Wall"/> stands, metres.</summary>
        protected const float WallAt = 5f;

        /// <summary>The meshes of Unity's own plain shapes.</summary>
        protected readonly HashSet<Mesh> Plain = new HashSet<Mesh>();
        private readonly List<Object> _made = new List<Object>();
        private HashSet<GameObject> _before;
        protected ArenaRefs Arena;
        protected ScriptedFighterInput Keys;
        protected SkillCaster Caster;

        protected T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _made.Add(o);
            return o;
        }

        [SetUp]
        public void SetUp()
        {
            Assume.That(FxLibrary.Instance, Is.Not.Null, "the effects library is written by the map builder");
            _before = new HashSet<GameObject>(SceneManager.GetActiveScene().GetRootGameObjects());
            foreach (PrimitiveType type in new[] { PrimitiveType.Cube, PrimitiveType.Sphere, PrimitiveType.Cylinder, PrimitiveType.Capsule })
            {
                GameObject shape = GameObject.CreatePrimitive(type);
                Plain.Add(shape.GetComponent<MeshFilter>().sharedMesh);
                Object.DestroyImmediate(shape);
            }
        }

        [TearDown]
        public void TearDown()
        {
            // The arena, and every effect that outlives what made it.
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
                if (!_before.Contains(root)) Object.Destroy(root);
            foreach (Object o in _made) Object.Destroy(o);
            _made.Clear();
        }

        protected void Build(PlayerClass who, SkillId[] skills, params Vector3[] bandits)
        {
            var configs = new ArenaConfigs
            {
                Fighter = Make<FighterConfig>(),
                Longsword = Make<LongswordConfig>(),
                Bandit = Make<BanditConfig>(),
                Overwhelmed = Make<OverwhelmedConfig>(),
                Arena = Make<ArenaConfig>(),
                Hud = Make<HudConfig>(),
                Roster = Make<ClassRoster>(),
                Perks = Make<PerkConfig>(),
                WizardSpells = Make<WizardSpellsConfig>(),
                RangerSkills = Make<RangerSkillsConfig>(),
                RogueSkills = Make<RogueSkillsConfig>(),
                FighterSkills = Make<FighterSkillsConfig>(),
            };
            configs.Bandit.AttackCooldown = new Vector2(100f, 100f);
            configs.Bandit.MaxHealth = 100000f;
            configs.Bandit.BlockChance = 0f;
            configs.Bandit.DetectionRadius = 0.5f;   // they stand still
            configs.Arena.Pillars = new Vector2[0];
            configs.Arena.PlayerSpawn = Vector3.zero;
            configs.Arena.BanditSpawns = bandits;
            ClassConfig cls = Make<ClassConfig>();
            cls.Class = who;
            cls.Weapon = configs.Longsword;
            cls.UsesMana = true;
            cls.MaxMana = 1000f;
            configs.Roster.Classes = new[] { cls };
            Arena = ArenaBuilder.Build(configs, default);
            Keys = new ScriptedFighterInput();
            Arena.Player.SetInput(Keys);
            Arena.Player.SetViewAngles(0f, 0f);
            Caster = Arena.Player.GetComponent<SkillCaster>();
            Caster.ApplyClass(cls, skills, new PerkId[0]);
        }

        // One shot of a weapon of the game's, straight ahead from the eyes.
        protected ArrowProjectile Shoot(string weapon, System.Action<BowConfig> change = null)
        {
            BowConfig bow = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<BowConfig>(Config + weapon + ".asset"));
            _made.Add(bow);
            bow.Gravity = 0f;
            change?.Invoke(bow);
            var ranged = Arena.Player.GetComponent<RangedAttack>();
            ranged.Configure(bow, Arena.Player, null, null);
            ranged.AmmoSource = null;
            ranged.ManaSource = null;
            ArrowProjectile shot = null;
            ranged.OnLoosed += a => shot = a;
            Assert.IsTrue(ranged.LooseNow(1f), "it shoots");
            return shot;
        }

        protected GameObject Wall(float slant)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(Arena.Root.transform, false);
            wall.transform.SetPositionAndRotation(new Vector3(0f, 1.5f, WallAt), Quaternion.Euler(0f, slant, 0f));
            wall.transform.localScale = new Vector3(8f, 5f, 0.4f);
            Physics.SyncTransforms();
            return wall;
        }

        protected static List<MeshRenderer> Drawn() =>
            Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled).ToList();

        // The points of all that is drawn under "thing", in "space".
        protected static List<Vector3> Points(GameObject thing, Transform space)
        {
            var points = new List<Vector3>();
            foreach (MeshRenderer r in thing.GetComponentsInChildren<MeshRenderer>())
                if (r.enabled && r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null)
                    foreach (Vector3 p in f.sharedMesh.vertices)
                        points.Add(space != null ? space.InverseTransformPoint(r.transform.TransformPoint(p)) : r.transform.TransformPoint(p));
            return points;
        }
    }
}
