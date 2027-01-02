using System.Linq;
using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    /// <summary>What armour does: each piece stops its part of a blow where it is worn, and its weight is felt and heard.</summary>
    public class OutfitTests
    {
        private static readonly ArmourPiece Helm = new ArmourPiece("helm", ArmourPlace.Head, ArmourWeight.Plate, 0.4f, 0.02f, 0.05f);
        private static readonly ArmourPiece Cap = new ArmourPiece("cap", ArmourPlace.Head, ArmourWeight.Leather, 0.1f, 0f, 0f);
        private static readonly ArmourPiece Cuirass = new ArmourPiece("cuirass", ArmourPlace.Body, ArmourWeight.Plate, 0.5f, 0.06f, 0.15f);
        private static readonly ArmourPiece Gloves = new ArmourPiece("gloves", ArmourPlace.Hands, ArmourWeight.Leather, 0.2f, 0.01f, 0f);
        private static readonly ArmourPiece Greaves = new ArmourPiece("greaves", ArmourPlace.Feet, ArmourWeight.Mail, 0.3f, 0.03f, 0.1f);

        private Outfit _outfit;

        [SetUp]
        public void SetUp() => _outfit = new Outfit();

        [Test]
        public void Nothing_StopsNothing_AndWeighsNothing()
        {
            foreach (HitZone zone in new[] { HitZone.Torso, HitZone.Head, HitZone.Arm, HitZone.Leg }) Assert.AreEqual(16f, _outfit.Through(16f, zone, DamageKind.Physical, 1f));
            Assert.AreEqual(1f, _outfit.MoveSpeed);
            Assert.AreEqual(1f, _outfit.Heard);
            Assert.IsEmpty(_outfit.Items);
            Assert.IsFalse(_outfit.Wears(null));
            Assert.IsNull(_outfit.Heaviest);
            Assert.IsNull(_outfit.WeightAt(ArmourPlace.Head), "nothing is made of nothing, not even of leather");
        }

        [TestCase(HitZone.Head, 0.4f)]
        [TestCase(HitZone.Torso, 0.5f)]
        [TestCase(HitZone.Arm, 0.2f)]
        [TestCase(HitZone.Leg, 0.3f)]
        public void EachPiece_StopsItsPart_WhereItIsWorn(HitZone zone, float stops)
        {
            foreach (ArmourPiece p in new[] { Helm, Cuirass, Gloves, Greaves }) _outfit.PutOn(p);
            Assert.AreEqual(stops, _outfit.Stops(zone), 1e-5f);
            Assert.AreEqual(20f * (1f - stops), _outfit.Through(20f, zone, DamageKind.Physical, 1f), 1e-4f);
        }

        [Test]
        public void AHelm_DoesNothingForTheLegs()
        {
            _outfit.PutOn(Helm);
            Assert.AreEqual(20f, _outfit.Through(20f, HitZone.Leg, DamageKind.Physical, 1f));
        }

        [TestCase(DamageKind.Fire)]
        [TestCase(DamageKind.Frost)]
        [TestCase(DamageKind.Lightning)]
        [TestCase(DamageKind.Poison)]
        public void Magic_GoesThrough(DamageKind kind)
        {
            _outfit.PutOn(Cuirass);
            Assert.AreEqual(20f, _outfit.Through(20f, HitZone.Torso, kind, 1f));
        }

        [Test]
        public void AgainstAMace_OnlyAShareOfItCounts()
        {
            _outfit.PutOn(Cuirass);
            Assert.AreEqual(15f, _outfit.Through(20f, HitZone.Torso, DamageKind.Physical, 0.5f), 1e-4f);
            Assert.AreEqual(20f, _outfit.Through(20f, HitZone.Torso, DamageKind.Physical, -1f), 1e-4f, "a blow is never made worse");
        }

        [Test]
        public void ItsWeight_AddsUp()
        {
            foreach (ArmourPiece p in new[] { Helm, Cuirass, Gloves, Greaves }) _outfit.PutOn(p);
            Assert.AreEqual(1f - 0.12f, _outfit.MoveSpeed, 1e-5f);
            Assert.AreEqual(1.3f, _outfit.Heard, 1e-5f);
        }

        [Test]
        public void WhatIsHeaviest_IsToldWhereverItIsWorn()
        {
            foreach ((ArmourPiece p, ArmourWeight most) in new[] { (Gloves, ArmourWeight.Leather), (Greaves, ArmourWeight.Mail), (Cuirass, ArmourWeight.Plate), (Cap, ArmourWeight.Plate) })
            {
                _outfit.PutOn(p);
                Assert.AreEqual(p.Weight, _outfit.WeightAt(p.Place));
                Assert.AreEqual(most, _outfit.Heaviest, $"after the {p.ItemId}");
            }
        }

        [Test]
        public void HoweverHeavy_OneStillMoves_AndNoPieceStopsMoreThanAll()
        {
            _outfit.PutOn(new ArmourPiece("anvil", ArmourPlace.Body, ArmourWeight.Plate, 3f, 2f, -1f));
            Assert.Greater(_outfit.MoveSpeed, 0f);
            Assert.AreEqual(0f, _outfit.Through(20f, HitZone.Torso, DamageKind.Physical, 1f));
            Assert.AreEqual(1f, _outfit.Heard, "nothing makes one quieter than without it");
        }

        [Test]
        public void PuttingOn_GivesBackWhatWasWornThere()
        {
            Assert.IsNull(_outfit.PutOn(Cap));
            int before = _outfit.Changes;
            Assert.AreEqual("cap", _outfit.PutOn(Helm));
            Assert.Greater(_outfit.Changes, before);
            Assert.AreEqual("helm", _outfit.At(ArmourPlace.Head));
            Assert.IsTrue(_outfit.Wears("helm"));
            Assert.IsFalse(_outfit.Wears("cap"));
            CollectionAssert.AreEqual(new[] { "helm" }, _outfit.Items.ToArray());
        }

        [Test]
        public void TakingOff_LeavesThePlaceBare()
        {
            _outfit.PutOn(Helm);
            _outfit.PutOn(Greaves);
            int before = _outfit.Changes;
            Assert.AreEqual("helm", _outfit.TakeOff(ArmourPlace.Head));
            int after = _outfit.Changes;
            Assert.Greater(after, before);
            Assert.IsNull(_outfit.TakeOff(ArmourPlace.Head));
            Assert.AreEqual(after, _outfit.Changes, "there was nothing to take off");
            Assert.IsNull(_outfit.At(ArmourPlace.Head));
            Assert.AreEqual(0f, _outfit.Stops(HitZone.Head));
            _outfit.PutOn(Helm);
            _outfit.Clear();
            Assert.IsEmpty(_outfit.Items);
        }

        [Test]
        public void TheItems_GoFromTheHeadDown()
        {
            foreach (ArmourPiece p in new[] { Greaves, Gloves, Cuirass, Helm }) _outfit.PutOn(p);
            CollectionAssert.AreEqual(new[] { "helm", "cuirass", "gloves", "greaves" }, _outfit.Items.ToArray());
        }

        [Test]
        public void WhatIsNoItem_CannotBeWorn() => Assert.Throws<System.ArgumentException>(() => _outfit.PutOn(default));
    }
}
