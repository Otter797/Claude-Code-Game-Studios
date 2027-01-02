using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Game;
using Gravelight.Loot;
using Gravelight.Player;
using Gravelight.Raid;
using Gravelight.Skills;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// What the tests of the minigames share that are played on the thing itself: a manor with only that one thing to find in it, the
    /// game's own loot settings, sounds and classes, and a player who stands before it.
    /// </summary>
    public abstract class LootWorkFixture
    {
        /// <summary>How long a picture of the game is here, seconds.</summary>
        protected const float Frame = 1f / 30f;
        private const string Config = "Assets/Gravelight/Config/";

        /// <summary>The game's settings, copies that a test may change.</summary>
        protected ArenaConfigs Configs;
        /// <summary>The raid that <see cref="Begin"/> began.</summary>
        protected RaidSession Raid;
        /// <summary>What the player does with the mouse and the keys.</summary>
        protected ScriptedMinigameInput Mini;
        /// <summary>The thing that is tested.</summary>
        protected LootInteractable Thing;
        /// <summary>The candle on the floor before it.</summary>
        protected Transform Candle;
        /// <summary>The sounds that the minigame has asked for.</summary>
        protected List<MinigameSound> Heard;
        private ArenaRefs _manor;
        private Object[] _owned;

        /// <summary>What kind of thing it is.</summary>
        protected abstract LootKind Kind { get; }
        /// <summary>Who tries it, unless a test wants someone else.</summary>
        protected abstract PlayerClass Usually { get; }
        protected FighterController Player => _manor.Player;
        protected Camera Eye => Player.GetComponentInChildren<Camera>();
        protected LootConfig Loot => Configs.Loot;
        protected GameObject Manor => _manor.Root;
        protected bool IsOver => !Raid.LootHost.IsActive;
        protected int Has(string item) => Raid.Carry.Gear.Count(item);

        [SetUp]
        public void SetUp()
        {
            Time.captureDeltaTime = Frame;
            Configs = new ArenaConfigs
            {
                Fighter = ScriptableObject.CreateInstance<FighterConfig>(),
                Longsword = ScriptableObject.CreateInstance<LongswordConfig>(),
                Bandit = ScriptableObject.CreateInstance<BanditConfig>(),
                Overwhelmed = ScriptableObject.CreateInstance<OverwhelmedConfig>(),
                Arena = ScriptableObject.CreateInstance<ArenaConfig>(),
                Hud = ScriptableObject.CreateInstance<HudConfig>(),
                Manor = ScriptableObject.CreateInstance<ManorConfig>(),
                Raid = ScriptableObject.CreateInstance<RaidConfig>(),
                Lockpick = ScriptableObject.CreateInstance<LockpickConfig>(),
                Roster = ScriptableObject.CreateInstance<ClassRoster>(),
                Perks = ScriptableObject.CreateInstance<PerkConfig>(),
                RangerSkills = ScriptableObject.CreateInstance<RangerSkillsConfig>(),
                FighterSkills = ScriptableObject.CreateInstance<FighterSkillsConfig>(),
                RogueSkills = ScriptableObject.CreateInstance<RogueSkillsConfig>(),
                WizardSpells = ScriptableObject.CreateInstance<WizardSpellsConfig>(),
                Vanish = ScriptableObject.CreateInstance<VanishConfig>(),
                Blink = ScriptableObject.CreateInstance<BlinkConfig>(),
                Audio = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<AudioConfig>(Config + "AudioConfig.asset")),
                Loot = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<LootConfig>(Config + "LootConfig.asset")),
            };
            // Nobody disturbs whoever is at work.
            Configs.Bandit.AttackCooldown = new Vector2(100f, 100f);
            Configs.Bandit.DetectionRadius = 0.5f;
            Configs.Raid.FindsShare = Vector2.zero;     // gold is gold here, not things worth as much
            Configs.Manor.LootSpots = Configs.Manor.LootSpots.Where(s => s.Kind == Kind).Take(1).ToArray();
            _owned = new Object[]
            {
                Configs.Fighter, Configs.Longsword, Configs.Bandit, Configs.Overwhelmed, Configs.Arena, Configs.Hud, Configs.Manor, Configs.Raid,
                Configs.Lockpick, Configs.Roster, Configs.Perks, Configs.RangerSkills, Configs.FighterSkills, Configs.RogueSkills, Configs.WizardSpells,
                Configs.Vanish, Configs.Blink, Configs.Audio, Configs.Loot,
            };
            Random.InitState(23);
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            if (_manor?.Root != null) Object.Destroy(_manor.Root);
            if (Candle != null) Object.Destroy(Candle.gameObject);
            foreach (Object o in _owned) Object.Destroy(o);
        }

        /// <summary>A raid, before the thing. A candle stands on the floor there, as in the game's own maps.</summary>
        protected IEnumerator Begin(PlayerClass? as_ = null)
        {
            PlayerClass who = as_ ?? Usually;
            Configs.Roster.Classes = new[] { UnityEditor.AssetDatabase.LoadAssetAtPath<ClassConfig>($"{Config}{who}Class.asset") };
            _manor = ManorBuilder.Build(Configs, default);
            Raid = _manor.Raid;
            Raid.TakesAllAtOnce = true;      // the page with the finds has tests of its own
            Thing = Raid.LootSpots.Single(l => l.Kind == Kind);
            GameObject stands = GameObject.Find(LootInteractable.CandleName + Thing.DisplayName);
            Candle = stands != null ? stands.transform : new GameObject(LootInteractable.CandleName + Thing.DisplayName).transform;
            Candle.position = Thing.transform.position + Thing.transform.forward * 1.1f;
            Assert.IsTrue(Raid.BeginEphemeralRaid(who));
            Player.SetInput(new ScriptedFighterInput());
            yield return null;
            Mini = new ScriptedMinigameInput();
            Raid.LootHost.SetInput(Mini);
            Heard = new List<MinigameSound>();
            Raid.LootHost.SoundRequested += Heard.Add;
            StandBefore();
            yield return Wait(0.6f);
        }

        /// <summary>Shows the player's hands in these gloves of the game's armour; "" = bare, as the class has them.</summary>
        protected void Wear(string gloves) => Player.GetComponent<SkillCaster>().Wear(gloves == "" ? null
            : UnityEditor.AssetDatabase.LoadAssetAtPath<ArmourConfig>(Config + "ArmourConfig.asset").Pieces.Single(p => p.Piece.ItemId == gloves).Arms);

        /// <summary>Puts the player where they can begin.</summary>
        protected virtual void StandBefore() => Stand(Thing.transform.position + Thing.transform.forward * 1.6f, Thing.transform.eulerAngles.y + 180f);

        protected void Stand(Vector3 at, float yaw)
        {
            var body = Player.GetComponent<CharacterController>();
            body.enabled = false;
            Player.transform.position = at + Vector3.up * 0.02f;
            body.enabled = true;
            Player.SetViewAngles(yaw, 0f);
        }

        /// <summary>Begins the minigame and waits until the eyes are there.</summary>
        protected IEnumerator Open()
        {
            Assert.IsTrue(Raid.TryStartLoot(Thing), "it can be tried");
            yield return Until(() => CloseUp.Of(Player).Arrived, 2f, "the eyes come up to it");
        }

        protected static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        protected static IEnumerator Until(System.Func<bool> so, float most, string what)
        {
            for (float t = 0f; !so(); t += Time.deltaTime)
            {
                Assert.Less(t, most, what);
                yield return null;
            }
        }

        /// <summary>All is as it was before the minigame.</summary>
        protected void AssertAllIsBack(Vector3 candleStood)
        {
            Assert.IsTrue(IsOver);
            Assert.Less(Eye.transform.localPosition.magnitude, 1e-4f, "the eyes are where they belong");
            Assert.Less(Vector3.Distance(candleStood, Candle.position), 1e-4f, "the candle stands where it stood");
            Assert.IsNull(Eye.transform.Find("CloseUp"), "no hands are left behind");
        }

        /// <summary>How many arms are before the eyes, and that where their sleeves end is not in the picture.</summary>
        protected int AssertSleeves(string when)
        {
            ArmRig[] arms = Eye.transform.Find("CloseUp").GetComponentsInChildren<ArmRig>();
            foreach (ArmRig arm in arms)
            {
                var skin = arm.GetComponentInChildren<SkinnedMeshRenderer>();
                var shape = new Mesh();
                skin.BakeMesh(shape, true);
                Vector3[] points = System.Array.ConvertAll(shape.vertices, p => skin.transform.TransformPoint(p));
                Object.Destroy(shape);
                float ends = points.Min(p => arm.Upper.InverseTransformPoint(p).z);
                foreach (Vector3 last in points.Where(p => arm.Upper.InverseTransformPoint(p).z < ends + 0.02f).Select(p => Eye.WorldToViewportPoint(p)))
                    Assert.IsTrue(last.z <= 0f || last.y < 0f || last.x < 0f || last.x > 1f, $"where the {(arm.Left ? "left" : "right")} sleeve ends is in the picture {when}, at {last}");
            }
            return arms.Length;
        }

        /// <summary>Where a text is on the screen: the words themselves, not the room they have.</summary>
        protected static Rect On(Text text)
        {
            var corners = new Vector3[4];
            text.rectTransform.GetWorldCorners(corners);
            Vector2 low = corners[0], high = corners[2];
            float scale = text.canvas.scaleFactor;
            var words = new Vector2(Mathf.Min(text.preferredWidth * scale, high.x - low.x), Mathf.Min(text.preferredHeight * scale, high.y - low.y));
            float across = text.alignment.ToString().EndsWith("Left") ? 0f : text.alignment.ToString().EndsWith("Right") ? 1f : 0.5f;
            float up = text.alignment.ToString().StartsWith("Upper") ? 1f : text.alignment.ToString().StartsWith("Lower") ? 0f : 0.5f;
            return new Rect(Mathf.Lerp(low.x, high.x - words.x, across), Mathf.Lerp(low.y, high.y - words.y, up), words.x, words.y);
        }

        /// <summary>The texts that can be read now.</summary>
        protected Text[] Texts => Raid.GetComponentsInChildren<Text>().Where(t => t.enabled && t.color.a > 0.3f && !string.IsNullOrEmpty(t.text)).ToArray();
        protected Text Named(string name) => Texts.SingleOrDefault(t => t.name == name);

        protected void AssertInPicture(Vector3 place, string what)
        {
            Vector3 seen = Eye.WorldToViewportPoint(place);
            Assert.IsTrue(seen.z > 0f && seen.x > 0.02f && seen.x < 0.98f && seen.y > 0.03f && seen.y < 0.97f, $"{what} is in the picture: {seen}");
        }

        /// <summary>The game's own sounds that are being played now or were played lately.</summary>
        protected AudioClip[] Played => _manor.Root.GetComponentInChildren<GameAudio>().GetComponentsInChildren<AudioSource>().Select(s => s.clip).Where(c => c != null).ToArray();
    }
}
