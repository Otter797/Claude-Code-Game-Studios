using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Game;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>No room holds two loot interactions locked to the same class, on either map.</summary>
    public sealed class LootRulesTests
    {
        private ManorConfig _layout;

        [SetUp]
        public void SetUp() => _layout = ScriptableObject.CreateInstance<ManorConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_layout);

        [Test]
        public void TheManor_HasNoRoomWithTwoInteractionsForOneClass()
        {
            CollectionAssert.IsEmpty(LootRules.SameClassClashes(_layout));
        }

        [Test]
        public void TheUndercity_HasNoRoomWithTwoInteractionsForOneClass()
        {
            UndercityLayout.Fill(_layout);
            CollectionAssert.IsEmpty(LootRules.SameClassClashes(_layout));
        }

        [Test]
        public void EveryManorInteraction_StandsInsideARoom()
        {
            for (int i = 0; i < _layout.LootSpots.Length; i++)
                Assert.IsNotNull(LootRules.RoomAt(_layout, LootRules.PlaceOf(_layout, i)), _layout.LootSpots[i].Name);
        }

        [Test]
        public void TwoForOneClassInARoom_AreReported_AndDifferentClassesAreNot()
        {
            _layout.Rooms = new[] { new ManorRoom("Hall", Vector2.zero, new Vector2(10f, 10f)), new ManorRoom("Cellar", new Vector2(20f, 0f), new Vector2(10f, 10f)) };
            _layout.SleepingBandits = new int[0];
            _layout.LootSpots = new[]
            {
                new LootSpot(LootKind.AlchemistSeal, "Seal", new Vector3(1f, 0f, 1f), 0f),
                new LootSpot(LootKind.PuzzleBox, "Box", new Vector3(-1f, 0f, 1f), 0f),       // a fighter's beside a wizard's: fine
                new LootSpot(LootKind.RitualSkulls, "Skulls", new Vector3(21f, 0f, 0f), 0f), // a wizard's in another room: fine
                new LootSpot(LootKind.RuneVault, "Vault", new Vector3(2f, 0f, 2f), 0f),      // for anyone
                new LootSpot(LootKind.CursedRelic, "Relic", new Vector3(3f, 0f, 3f), 0f),    // for anyone
            };
            CollectionAssert.IsEmpty(LootRules.SameClassClashes(_layout));

            _layout.LootSpots[2].Position = new Vector3(3f, 0f, -3f);   // the skulls move in with the seal
            List<string> clashes = LootRules.SameClassClashes(_layout);
            Assert.AreEqual(1, clashes.Count);
            StringAssert.Contains("Hall", clashes[0]);
            StringAssert.Contains("Wizard", clashes[0]);
        }

        [Test]
        public void Pickpocketing_CountsWhereItsSleeperLies()
        {
            _layout.Rooms = new[] { new ManorRoom("Hall", Vector2.zero, new Vector2(10f, 10f)), new ManorRoom("Cellar", new Vector2(20f, 0f), new Vector2(10f, 10f)) };
            _layout.Bandits = new[] { new Vector3(21f, 0f, 1f), new Vector3(2f, 0f, 2f) };
            _layout.SleepingBandits = new[] { 1 };
            _layout.LootSpots = new[]
            {
                new LootSpot(LootKind.Safe, "Safe", new Vector3(-2f, 0f, 0f), 0f),
                new LootSpot(LootKind.Pickpocket, "Sleeper", Vector3.zero, 0f),
            };
            Assert.AreEqual(1, LootRules.SameClassClashes(_layout).Count, "the sleeper lies in the hall with the safe");
            _layout.SleepingBandits = new[] { 0 };
            CollectionAssert.IsEmpty(LootRules.SameClassClashes(_layout), "the sleeper in the cellar is fine");
        }

        [Test]
        public void EachKind_BelongsToItsClass()
        {
            Assert.AreEqual(PlayerClass.Rogue, LootRules.ClassOf(LootKind.Safe));
            Assert.AreEqual(PlayerClass.Ranger, LootRules.ClassOf(LootKind.HiddenMechanism));
            Assert.AreEqual(PlayerClass.Wizard, LootRules.ClassOf(LootKind.RitualSkulls));
            Assert.AreEqual(PlayerClass.Fighter, LootRules.ClassOf(LootKind.Winch));
            Assert.IsNull(LootRules.ClassOf(LootKind.RuneVault));
        }
    }
}
