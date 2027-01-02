using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The armour there is (2027-01-01): each piece has its picture, its price, its size and its sound, and the heavier ones protect better and cost more, in gold, in speed and in quiet.</summary>
    public sealed class ArmourConfigTests
    {
        private const string Config = "Assets/Gravelight/Config/";

        private static T Load<T>(string name) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(Config + name + ".asset");
            Assert.IsNotNull(asset, name);
            return asset;
        }

        private static ArmourItem[] Pieces => Load<ArmourConfig>("ArmourConfig").Pieces;

        private static ArmourPiece The(ArmourPlace place, ArmourWeight weight) => Pieces.Single(p => p.Piece.Place == place && p.Piece.Weight == weight).Piece;

        [Test]
        public void EveryPiece_HasAName_APicture_ASize_APrice_AndOneMerchant()
        {
            var raid = Load<RaidConfig>("RaidConfig");
            var shop = Load<ShopConfig>("ShopConfig");
            Assert.AreSame(Load<ArmourConfig>("ArmourConfig"), raid.Armour, "the raid knows of it");
            Assert.AreEqual(12, Pieces.Select(p => p.Piece.ItemId).Distinct().Count());
            foreach (ArmourItem p in Pieces)
            {
                string id = p.Piece.ItemId;
                Assert.IsNotEmpty(p.DisplayName, id);
                raid.SizeOf(id, out int across, out int down);
                Assert.AreEqual((2, p.Piece.Place == ArmourPlace.Body ? 3 : 2), (across, down), id);
                Sprite picture = raid.IconFor(id);
                Assert.IsNotNull(picture, $"no picture of '{id}'");
                Assert.AreEqual(across / (float)down, picture.rect.width / picture.rect.height, 0.02f, $"'{id}' takes {across} by {down} places");
                Assert.IsTrue(shop.TryGetItem(id, out ItemOffer offer), $"'{id}' is sold");
                Assert.That(shop.SecondHand(id), Is.InRange(1, offer.Price - 1), $"what the fence gives for '{id}'");
                Assert.AreEqual(1, Enumerable.Range(0, shop.Merchants.Length).Count(m => shop.WaresOf(m).Exists(o => o.ItemId == id)), $"merchants who sell '{id}'");
            }
        }

        [Test]
        public void TheHeavier_ProtectsBetter_AndCostsMore([Values] ArmourPlace place)
        {
            var shop = Load<ShopConfig>("ShopConfig");
            foreach ((ArmourWeight light, ArmourWeight heavy) in new[] { (ArmourWeight.Leather, ArmourWeight.Mail), (ArmourWeight.Mail, ArmourWeight.Plate) })
            {
                ArmourPiece a = The(place, light), b = The(place, heavy);
                Assert.Greater(b.Stops, a.Stops, "what it stops");
                Assert.Less(b.Stops, 0.6f, "and a blow is always felt");
                Assert.GreaterOrEqual(b.Slows, a.Slows, "what it slows");
                Assert.Greater(b.Heard, a.Heard, "how far it is heard");
                shop.TryGetItem(a.ItemId, out ItemOffer cheap);
                shop.TryGetItem(b.ItemId, out ItemOffer dear);
                Assert.Greater(dear.Price, cheap.Price, "gold");
            }
        }

        // Whoever goes in full plate does not outrun a bandit, and whoever goes in leather does; in mail the two are as fast as each other.
        [Test]
        public void InFullPlate_NobodyOutrunsABandit_InLeatherTheyDo()
        {
            float walks = Load<FighterConfig>("FighterConfig").WalkSpeed, runs = Load<BanditConfig>("BanditConfig").MoveSpeed;
            float In(ArmourWeight weight)
            {
                var outfit = new Outfit();
                for (int p = 0; p < Outfit.Places; p++) outfit.PutOn(The((ArmourPlace)p, weight));
                return walks * outfit.MoveSpeed;
            }
            Assert.Less(In(ArmourWeight.Plate), runs, "metres a second in plate");
            Assert.Greater(In(ArmourWeight.Leather), runs, "in leather");
            Assert.AreEqual(runs, In(ArmourWeight.Mail), 0.1f, "in mail");
            Assert.Greater(In(ArmourWeight.Plate), runs * 0.85f, "but it is not stuck to the floor");
        }

        [Test]
        public void TheClasses_WearWhatTheyAreMadeFor_AndTheStarterSet_FitsThemAll()
        {
            foreach ((string cls, ArmourWeight most) in new[] { ("Fighter", ArmourWeight.Plate), ("Ranger", ArmourWeight.Mail), ("Rogue", ArmourWeight.Leather), ("Wizard", ArmourWeight.Leather) })
                Assert.AreEqual(most, Load<ClassConfig>(cls + "Class").HeaviestArmour, cls);
            ArmourPiece[] starter = Load<ArmourConfig>("ArmourConfig").StarterSet.Select(id => Pieces.Single(p => p.Piece.ItemId == id).Piece).ToArray();
            CollectionAssert.AreEquivalent(new[] { ArmourPlace.Head, ArmourPlace.Body, ArmourPlace.Hands, ArmourPlace.Feet }, starter.Select(p => p.Place));
            Assert.IsTrue(starter.All(p => p.Weight == ArmourWeight.Leather));
        }

        // One piece of code bends them all (ArmRig): it needs every joint, each lying along the way to the next; and a weapon hangs from hands of one size on arms of one length.
        [Test]
        public void Gloves_AreArmsOfTheSameSize_WithAllTheirJoints([Values("leather_gloves", "mail_gauntlets", "steel_gauntlets")] string itemId)
        {
            GameObject gloves = Pieces.Single(p => p.Piece.ItemId == itemId).Arms, bare = Load<ClassConfig>("FighterClass").Arms;
            Assert.IsNotNull(gloves, "they are seen on the hands");
            Assert.AreNotSame(bare, gloves);
            foreach (bool left in new[] { false, true })
            {
                ArmRig own = bare.GetComponentsInChildren<ArmRig>(true).Single(a => a.Left == left), gloved = gloves.GetComponentsInChildren<ArmRig>(true).Single(a => a.Left == left);
                Assert.AreEqual(ArmRig.Fingers * ArmRig.FingerJoints, gloved.Joints.Length);
                Assert.AreEqual(own.Length, gloved.Length, 0.002f, "metres from the shoulder to the wrist");
                float HandLong(ArmRig rig) => rig.Hand.InverseTransformPoint(rig.Joints[2 * ArmRig.FingerJoints].position).magnitude;
                Assert.AreEqual(HandLong(own), HandLong(gloved), 0.002f, "metres from the wrist to the knuckle of the middle finger");
                for (int f = 0; f < ArmRig.Fingers; f++)
                {
                    Assert.Greater(gloved.Thick[f], 0.004f, "half the thickness of a finger, metres");
                    Assert.Greater(gloved.Tips[f], 0.01f, "how long its last joint is, metres");
                }
                foreach (Transform next in new[] { gloved.Fore, gloved.Hand }.Concat(gloved.Joints.Where((_, j) => j % ArmRig.FingerJoints > 0)))
                    Assert.Less(Vector3.Angle(next.localPosition, Vector3.forward), 1f, $"degrees between the way to {next.name} and how the joint before it lies");
                SkinnedMeshRenderer skin = gloved.GetComponentInChildren<SkinnedMeshRenderer>(true);
                Mesh mesh = skin.sharedMesh;
                Assert.Greater(mesh.vertexCount, 1000, "points");
                Assert.AreEqual(mesh.vertexCount, mesh.boneWeights.Length, "each hangs on a joint");
                Assert.AreEqual(mesh.subMeshCount, skin.sharedMaterials.Length);
                Assert.IsTrue(skin.sharedMaterials.All(m => m != null), "of something");
            }
        }

        [Test]
        public void EachWeight_HasItsSounds_AndOnlyLeatherStepsAreQuiet()
        {
            var audio = Load<AudioConfig>("AudioConfig");
            int kinds = System.Enum.GetValues(typeof(ArmourWeight)).Length;
            foreach (AudioClip[] clips in new[] { audio.ArmourStruck, audio.ArmourPutOn })
            {
                Assert.AreEqual(kinds, clips.Length);
                Assert.IsTrue(clips.All(c => c != null));
            }
            CollectionAssert.AreEqual(new[] { false, true, true }, audio.ArmourSteps.Select(c => c != null));
        }

        [Test]
        public void Found_TurnsUpAsOftenAsItSays()
        {
            var armour = ScriptableObject.CreateInstance<ArmourConfig>();
            try
            {
                armour.Pieces = new[]
                {
                    new ArmourItem("common", "", ArmourPlace.Head, ArmourWeight.Leather, 0f, 0f, 0f, 3f), new ArmourItem("never", "", ArmourPlace.Head, ArmourWeight.Leather, 0f, 0f, 0f, 0f),
                    new ArmourItem("rare", "", ArmourPlace.Head, ArmourWeight.Plate, 0f, 0f, 0f, 1f),
                };
                string[] found = Enumerable.Range(0, 100).Select(i => armour.Found((i + 0.5f) / 100f)).ToArray();
                Assert.AreEqual((75, 25), (found.Count(f => f == "common"), found.Count(f => f == "rare")));
                Assert.AreEqual("rare", armour.Found(1f));
                armour.Pieces = new ArmourItem[0];
                Assert.IsNull(armour.Found(0.5f));
                Assert.IsNull(armour.FirstFor(ArmourPlace.Head));
                Assert.IsFalse(armour.TryGet("common", out _));
            }
            finally { Object.DestroyImmediate(armour); }
        }

        [Test]
        public void TheFence_PaysAShare_ToTheNearestFive()
        {
            var shop = ScriptableObject.CreateInstance<ShopConfig>();
            try
            {
                shop.ArmourSellsFor = 0.4f;
                shop.Items = new[] { new ItemOffer("cheap", 20), new ItemOffer("dear", 220), new ItemOffer("odd", 64), new ItemOffer("rag", 3) };
                Assert.AreEqual((10, 90, 25, 1), (shop.SecondHand("cheap"), shop.SecondHand("dear"), shop.SecondHand("odd"), shop.SecondHand("rag")));
                Assert.AreEqual(0, shop.SecondHand("not sold at all"));
            }
            finally { Object.DestroyImmediate(shop); }
        }
    }
}
