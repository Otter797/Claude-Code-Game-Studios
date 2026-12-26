using System.Collections.Generic;
using Gravelight.EditorTools;
using NUnit.Framework;
using UnityEditor;

namespace Gravelight.Tests.EditMode
{
    /// <summary>Each picture a material reads is imported as what the material reads it as.</summary>
    public class TextureUseTests
    {
        // How many wrong pictures a failure names before it only counts the rest.
        private const int Named = 12;

        [TestCase("normalTexture", TextureUse.Kind.Normal)]              // the glTF importer's materials
        [TestCase("metallicRoughnessTexture", TextureUse.Kind.Data)]
        [TestCase("occlusionTexture", TextureUse.Kind.Data)]
        [TestCase("baseColorTexture", TextureUse.Kind.Colour)]
        [TestCase("emissiveTexture", TextureUse.Kind.Colour)]
        [TestCase("_NormalMap", TextureUse.Kind.Normal)]                 // HDRP's Lit
        [TestCase("_MaskMap", TextureUse.Kind.Data)]
        [TestCase("_BaseColorMap", TextureUse.Kind.Colour)]
        [TestCase("_EmissiveColorMap", TextureUse.Kind.Colour)]
        public void KindOf_TellsWhatASlotReads(string slot, TextureUse.Kind kind)
        {
            Assert.AreEqual(kind, TextureUse.KindOf(slot));
        }

        [Test]
        public void KindOf_ASlotItDoesNotKnow_IsLeftAlone()
        {
            Assert.IsNull(TextureUse.KindOf("_SomeOtherMap"));
        }

        [Test]
        public void ANormalMap_IsRightOnlyImportedAsOne()
        {
            Assert.IsTrue(TextureUse.Right(TextureUse.Kind.Normal, TextureImporterType.NormalMap, false));
            Assert.IsFalse(TextureUse.Right(TextureUse.Kind.Normal, TextureImporterType.Default, true), "read as colours it leans the surface over");
            Assert.IsFalse(TextureUse.Right(TextureUse.Kind.Normal, TextureImporterType.Default, false));
        }

        [Test]
        public void AMapOfNumbers_IsRightOnlyWhenNotReadAsColours()
        {
            Assert.IsTrue(TextureUse.Right(TextureUse.Kind.Data, TextureImporterType.Default, false));
            Assert.IsFalse(TextureUse.Right(TextureUse.Kind.Data, TextureImporterType.Default, true), "read as colours a rough surface turns glossy");
            Assert.IsFalse(TextureUse.Right(TextureUse.Kind.Data, TextureImporterType.NormalMap, false));
        }

        [Test]
        public void AColourPicture_IsRightUnlessImportedAsANormalMap()
        {
            Assert.IsTrue(TextureUse.Right(TextureUse.Kind.Colour, TextureImporterType.Default, true));
            Assert.IsTrue(TextureUse.Right(TextureUse.Kind.Colour, TextureImporterType.Sprite, true));
            Assert.IsFalse(TextureUse.Right(TextureUse.Kind.Colour, TextureImporterType.NormalMap, false));
        }

        [Test]
        public void EveryPictureAModelReads_IsImportedAsWhatItIsReadAs()
        {
            List<string> wrong = TextureUse.Wrong();
            string named = string.Join("\n", wrong.GetRange(0, System.Math.Min(Named, wrong.Count)));
            Assert.IsEmpty(wrong, $"{wrong.Count} picture(s) are imported wrong (the map builder sets them right):\n{named}");
        }
    }
}
