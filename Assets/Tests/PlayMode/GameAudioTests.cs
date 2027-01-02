using System.Collections;
using System.Linq;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Loot;
using Gravelight.Player;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>Build step 6 sound: the right clip plays for swings, footsteps, hits, blocks and cultist bolts.</summary>
    public class GameAudioTests
    {
        private ArenaRefs _arena;
        private ArenaConfigs _configs;
        private ScriptedFighterInput _input;
        private GameAudio _audio;
        private readonly System.Collections.Generic.List<Object> _more = new System.Collections.Generic.List<Object>();

        private static AudioClip Clip(string name) => AudioClip.Create(name, 4410, 1, 44100, false);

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
                Audio = ScriptableObject.CreateInstance<AudioConfig>(),
            };
            _configs.Fighter.MaxHealth = 1000f;
            _configs.Bandit.AttackCooldown = new Vector2(100f, 100f);
            _configs.Bandit.MaxHealth = 1000f;
            _configs.Arena.Pillars = new Vector2[0];
            _configs.Arena.PlayerSpawn = Vector3.zero;
            AudioConfig a = _configs.Audio;
            a.Swing = Clip("swing");
            a.Footsteps = new[] { Clip("step") };
            a.HitFlesh = Clip("hit");
            a.BlockClang = Clip("clang");
            a.BoltCast = Clip("bolt");
            a.DripInterval = new Vector2(1000f, 1000f);   // no drips during tests
        }

        [TearDown]
        public void TearDown()
        {
            if (_arena?.Root != null) Object.Destroy(_arena.Root);
            foreach (Object o in new Object[]
                     { _configs.Fighter, _configs.Longsword, _configs.Bandit, _configs.Overwhelmed, _configs.Arena, _configs.Hud, _configs.Audio })
                Object.Destroy(o);
            foreach (Object o in _more) Object.Destroy(o);
            _more.Clear();
        }

        private IEnumerator Build(Vector3 enemy)
        {
            _configs.Arena.BanditSpawns = new[] { enemy };
            _arena = ArenaBuilder.Build(_configs, default);
            _input = new ScriptedFighterInput();
            _arena.Player.SetInput(_input);
            _arena.Player.SetViewAngles(0f, 0f);
            _audio = _arena.Root.GetComponentInChildren<GameAudio>();
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Swing_PlaysTheSwingClip()
        {
            yield return Build(new Vector3(0f, 0f, 12f));
            Assert.IsNotNull(_audio, "the arena builder adds GameAudio when an AudioConfig is given");
            _input.PressAttack();
            yield return null;
            yield return null;
            Assert.AreEqual(_configs.Audio.Swing, _audio.LastClip);
        }

        [UnityTest]
        public IEnumerator Walking_PlaysFootstepsAboutOncePerStride()
        {
            yield return Build(new Vector3(0f, 0f, 20f));
            int before = _audio.Played;
            Vector3 start = _arena.Player.transform.position;
            _input.Move = new Vector2(1f, 0f);
            yield return new WaitForSeconds(2f);
            _input.Move = Vector2.zero;
            float walked = Vector3.Distance(start, _arena.Player.transform.position);
            int steps = _audio.Played - before;
            Assert.Greater(walked, 3f, "the player walked");
            int expected = Mathf.FloorToInt((walked - _configs.Audio.StrideMetres * 0.5f) / _configs.Audio.StrideMetres) + 1;
            Assert.That(steps, Is.InRange(expected - 1, expected + 1), $"{walked:0.0} m walked");
            Assert.AreEqual(_configs.Audio.Footsteps[0], _audio.LastClip);
        }

        [UnityTest]
        public IEnumerator PlayerHit_PlaysFleshAndBlockedHit_PlaysTheClang()
        {
            yield return Build(new Vector3(0f, 0f, 20f));
            _arena.Player.ReceiveHit(new Hit(5f, new Vector3(0f, 0f, 3f), null));
            Assert.AreEqual(_configs.Audio.HitFlesh, _audio.LastClip);

            // The first hit staggers; hold block until the guard is actually up.
            _input.BlockHeld = true;
            float start = Time.time;
            while (!_arena.Player.IsBlocking && Time.time - start < 2f) yield return null;
            Assert.IsTrue(_arena.Player.IsBlocking, "guard raised");
            _arena.Player.ReceiveHit(new Hit(5f, new Vector3(0f, 0f, 3f), null));
            Assert.AreEqual(_configs.Audio.BlockClang, _audio.LastClip);
        }

        [UnityTest]
        public IEnumerator ABlow_SoundsLikeWhatItLandsOn()
        {
            _configs.Audio.ArmourStruck = new[] { Clip("on leather"), Clip("on mail") };
            yield return Build(new Vector3(0f, 0f, 20f));
            void Struck(HitZone zone, DamageKind kind) => _arena.Player.ReceiveHit(new Hit(5f, new Vector3(0f, 0f, 3f), null, kind, zone, null));
            _arena.Player.Outfit.PutOn(new ArmourPiece("coif", ArmourPlace.Head, ArmourWeight.Mail, 0.2f, 0f, 0f));
            _arena.Player.Outfit.PutOn(new ArmourPiece("greaves", ArmourPlace.Feet, ArmourWeight.Plate, 0.2f, 0f, 0f));

            Struck(HitZone.Head, DamageKind.Physical);
            Assert.AreEqual(_configs.Audio.ArmourStruck[1], _audio.LastClip);
            Struck(HitZone.Torso, DamageKind.Physical);
            Assert.AreEqual(_configs.Audio.HitFlesh, _audio.LastClip, "nothing is worn there");
            Struck(HitZone.Head, DamageKind.Physical);
            Struck(HitZone.Head, DamageKind.Lightning);
            Assert.AreEqual(_configs.Audio.HitFlesh, _audio.LastClip, "magic does not strike the rings");
            Struck(HitZone.Head, DamageKind.Physical);
            Struck(HitZone.Leg, DamageKind.Physical);
            Assert.AreEqual(_configs.Audio.HitFlesh, _audio.LastClip, "there is no sound for plate here");
        }

        [UnityTest]
        public IEnumerator StepsInMail_JingleToo_AndInLeatherTheyDoNot([Values(ArmourWeight.Leather, ArmourWeight.Mail)] ArmourWeight weight)
        {
            _configs.Audio.ArmourSteps = new[] { null, Clip("jingle") };
            yield return Build(new Vector3(0f, 0f, 20f));
            _arena.Player.Outfit.PutOn(new ArmourPiece("shirt", ArmourPlace.Body, weight, 0.2f, 0f, 0.3f));
            int before = _audio.Played;
            _input.Move = new Vector2(1f, 0f);
            for (float t = 0f; _audio.Played == before && t < 3f; t += Time.deltaTime) yield return null;
            _input.Move = Vector2.zero;

            Assert.AreEqual(weight == ArmourWeight.Mail ? 2 : 1, _audio.Played - before, "sounds of one step");
            Assert.AreEqual(_configs.Audio.Footsteps[0], _audio.LastClip);
        }

        [UnityTest]
        public IEnumerator PuttingArmourOn_IsHeard_ByWhatItIsMadeOf()
        {
            _configs.Audio.ArmourPutOn = new[] { Clip("leather on"), Clip("mail on") };
            yield return BeginRaid();
            RaidSession raid = _arena.Raid;
            _configs.Raid.Armour = ScriptableObject.CreateInstance<ArmourConfig>();
            _more.Add(_configs.Raid.Armour);
            foreach ((string id, int sound) in new[] { ("leather_cap", 0), ("mail_coif", 1) })
            {
                raid.ChosenBaseClass.HeaviestArmour = ArmourWeight.Mail;
                Assert.AreEqual(1, raid.Bag.Take(id, 1));
                Assert.IsTrue(raid.PutOn(raid.Bag.Store.Find(id)));
                Assert.AreEqual(_configs.Audio.ArmourPutOn[sound], _audio.LastClip);
            }
            Assert.IsTrue(raid.TakeOff(ArmourPlace.Head));
            Assert.AreEqual(_configs.Audio.ArmourPutOn[1], _audio.LastClip);
        }

        [UnityTest]
        public IEnumerator CultistBolt_PlaysTheBoltClip()
        {
            yield return Build(new Vector3(0f, 0f, 20f));
            EnemyBolt bolt = EnemyBolt.Launch(null, _arena.Player, new Vector3(0f, 1.5f, 15f), new Vector3(0f, 1.5f, 30f), 5f, 1f, Color.magenta);
            Assert.AreEqual(_configs.Audio.BoltCast, _audio.LastClip);
            Object.Destroy(bolt.gameObject);
        }

        // In the manor, with a longsword and nobody near, when the raid has begun.
        private IEnumerator BeginRaid()
        {
            var fighter = ScriptableObject.CreateInstance<ClassConfig>();
            (fighter.Class, fighter.Weapon, fighter.WeaponItemId, fighter.StarterWeapons) = (PlayerClass.Fighter, _configs.Longsword, "longsword", 1);
            (_configs.Manor, _configs.Raid, _configs.Lockpick) = (ScriptableObject.CreateInstance<ManorConfig>(), ScriptableObject.CreateInstance<RaidConfig>(), ScriptableObject.CreateInstance<LockpickConfig>());
            (_configs.Roster, _configs.Loot) = (ScriptableObject.CreateInstance<ClassRoster>(), ScriptableObject.CreateInstance<LootConfig>());
            _configs.Roster.Classes = new[] { fighter };
            _more.AddRange(new Object[] { fighter, _configs.Manor, _configs.Raid, _configs.Lockpick, _configs.Roster, _configs.Loot });
            _configs.Bandit.DetectionRadius = 0.5f;
            _arena = ManorBuilder.Build(_configs, default);
            _arena.Player.SetInput(new ScriptedFighterInput());
            _arena.Raid.UseEphemeralStash();
            yield return null;
            Assert.IsTrue(_arena.Raid.BeginRaid());
            yield return null;
            _audio = _arena.Root.GetComponentInChildren<GameAudio>();
        }

        // A raid makes its minigames when it starts, and in the game's own maps that is after the sound has.
        [UnityTest]
        public IEnumerator TheLockOfAChest_IsHeard()
        {
            _configs.Audio.LockClick = Clip("click");
            yield return BeginRaid();
            RaidSession raid = _arena.Raid;
            var picks = new ScriptedLockpickInput { Speed = 2000f };
            var lockpick = raid.GetComponent<LockpickMinigame>();
            lockpick.SetInput(picks);
            Assert.IsTrue(raid.TryStartLockpicking(Object.FindFirstObjectByType<LockedChest>()));
            picks.TargetAngle = lockpick.Model.SweetSpotAngle;
            yield return new WaitForSeconds(0.3f);
            picks.TensionHeld = true;
            for (float t = 0f; _audio.LastClip == null && t < 1f; t += Time.deltaTime) yield return null;   // it clicks as it begins to turn
            Assert.AreEqual(_configs.Audio.LockClick, _audio.LastClip);
        }

        [UnityTest]
        public IEnumerator WhatIsFound_IsHeard_AsItShows_AndAsItIsTaken()
        {
            (_configs.Audio.Coins, _configs.Audio.BagRustle, _configs.Audio.FindShows) = (Clip("coins"), Clip("rustle"), Clip("shows"));
            yield return BeginRaid();
            RaidSession raid = _arena.Raid;
            // Some gold and a treasure, in the strongbox.
            (_configs.Raid.FindsShare, _configs.Loot.TreasureChance) = (Vector2.zero, 1f);
            LootInteractable safe = raid.LootSpots.First(l => l != null && l.Kind == LootKind.Safe);
            safe.Resolve(PuzzleState.Solved, raid.LootContext());
            Assert.IsTrue(raid.LookInto(safe));
            yield return null;
            Assert.IsTrue(raid.UncoverNext());
            Assert.AreEqual(_configs.Audio.FindShows, _audio.LastClip);
            while (raid.UncoverNext()) { }

            GridStore.Block coins = raid.Box.Store.Find(LootBox.Coins);
            Assert.IsTrue(raid.TakeOut(coins));
            Assert.AreEqual(_configs.Audio.Coins, _audio.LastClip);
            Assert.IsTrue(raid.TakeOut(raid.Box.Store.Blocks[0]));
            Assert.AreEqual(_configs.Audio.BagRustle, _audio.LastClip);
        }
    }
}
