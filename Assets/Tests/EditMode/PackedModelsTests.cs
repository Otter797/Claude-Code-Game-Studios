using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravelight.EditorTools;
using Gravelight.ModelImport;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The downloaded models' pictures go into the game packed for the graphics card. Left as they were they made up 5.3 GB of it, and as
    /// much of the card's memory. Nothing else about the models may change by it.
    /// </summary>
    public sealed class PackedModelsTests
    {
        private const string Aside = "Assets/PackedModelsTests";

        [TearDown]
        public void PutAway()
        {
            if (AssetDatabase.IsValidFolder(Aside)) AssetDatabase.DeleteAsset(Aside);
        }

        [Test]
        public void EveryModelsPictures_ArePacked()
        {
            string[] models = PackedModels.All().ToArray();
            Assert.That(models.Length, Is.GreaterThan(50), "there are models to look at");
            foreach (string path in models)
            {
                var importer = AssetImporter.GetAtPath(path) as PackedGlbImporter;
                Assert.That(importer, Is.Not.Null, $"{path} comes in another way");
                foreach (Texture2D picture in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Texture2D>())
                {
                    Assert.That(picture.format, Is.EqualTo(PackedGlbImporter.Packing), $"{path}: {picture.name}");
                    Assert.That(Mathf.Max(picture.width, picture.height), Is.LessThanOrEqualTo(importer.LargestPicture), $"{path}: {picture.name}");
                    Assert.That(picture.mipmapCount, Is.GreaterThan(1), $"{path}: {picture.name} has no smaller ones for further off");
                }
            }
        }

        [TestCase(true, 64)]
        [TestCase(true, 16)]
        [TestCase(false, 16)]
        public void APackedPicture_ShowsWhatItShowed(bool colour, int largest)
        {
            Color32[] shown = { new Color32(200, 40, 30, 255), new Color32(20, 160, 60, 255), new Color32(128, 128, 255, 255), new Color32(90, 90, 90, 40) };
            var picture = new Texture2D(64, 32, TextureFormat.RGBA32, true, !colour);
            // Four fields side by side.
            for (int y = 0; y < 32; y++) for (int x = 0; x < 64; x++) picture.SetPixel(x, y, shown[x / 16]);
            picture.Apply(true, false);

            PackedGlbImporter.Pack(picture, largest);

            Assert.That((picture.width, picture.height), Is.EqualTo((largest, largest / 2)));
            Assert.That(picture.format, Is.EqualTo(PackedGlbImporter.Packing));
            Assert.That(GraphicsFormatUtility.IsSRGBFormat(picture.graphicsFormat), Is.EqualTo(colour), "a colour stays a colour and a measure a measure");
            Color32[] now = ModelMaterials.Texels(picture);
            for (int field = 0; field < shown.Length; field++)
            {
                Color32 there = now[largest * (largest / 4) + largest / 4 * field + largest / 8];
                foreach ((int was, int isNow) in new[] { ((int)shown[field].r, (int)there.r), (shown[field].g, there.g), (shown[field].b, there.b), (shown[field].a, there.a) })
                    Assert.That(isNow, Is.EqualTo(was).Within(4), $"field {field}: {shown[field]} has become {there}");
            }
            Object.DestroyImmediate(picture);
        }

        [TestCase("Treasures/bronze_bell.glb")]
        [TestCase("TreasureChest/TreasureChest.glb")] // its lid moves
        public void APackedModel_HasThePartsThatThePackageGivesIt_UnderTheSameNumbers(string file)
        {
            string path = $"{PackedModels.Folder}/{file}", copy = Unpacked(path);
            Assert.That(AssetImporter.GetAtPath(copy), Is.Not.InstanceOf<PackedGlbImporter>());
            List<string> packed = Parts(path), plain = Parts(copy);
            Assert.That(plain.Except(packed), Is.Empty, "what packing leaves out");
            Assert.That(packed.Except(plain), Is.Empty, "what packing adds");
            Assert.That(packed.Count, Is.EqualTo(plain.Count).And.GreaterThan(5));
        }

        [Test]
        public void ANewModel_IsPacked_AndKeepsItsSettings()
        {
            string copy = Unpacked($"{PackedModels.Folder}/Treasures/bronze_bell.glb");
            AssetImporter before = AssetImporter.GetAtPath(copy);
            using (var settings = new SerializedObject(before))
            {
                settings.FindProperty("importSettings.anisotropicFilterLevel").intValue = 5;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
            before.SaveAndReimport();

            Assert.That(PackedModels.Turn(copy), Is.True);

            Texture2D picture = AssetDatabase.LoadAllAssetsAtPath(copy).OfType<Texture2D>().First();
            Assert.That(picture.format, Is.EqualTo(PackedGlbImporter.Packing));
            Assert.That(picture.anisoLevel, Is.EqualTo(5), "how sharp it is from the side");
            Assert.That(PackedModels.Turn(copy), Is.False, "once is enough");
        }

        [TestCase(40f, 6, 15f)]
        [TestCase(20f, 8, 0f)]
        public void ACutInTheShading_IsClosed_WhereItIsSmallEnough(float upTo, int corners, float ridge)
        {
            // Two boards that meet at a ridge, thirty degrees apart, each shaded for itself.
            Vector3 left = Quaternion.Euler(0f, 0f, 15f) * Vector3.left, right = Quaternion.Euler(0f, 0f, -15f) * Vector3.right, on = Vector3.forward;
            Vector3 upLeft = Quaternion.Euler(0f, 0f, 15f) * Vector3.up, upRight = Quaternion.Euler(0f, 0f, -15f) * Vector3.up;
            var mesh = new Mesh
            {
                vertices = new[] { left, left + on, Vector3.zero, on, Vector3.zero, on, right, right + on },
                normals = new[] { upLeft, upLeft, upLeft, upLeft, upRight, upRight, upRight, upRight },
                triangles = new[] { 0, 1, 2, 2, 1, 3, 4, 5, 6, 6, 5, 7 },
            };

            Smoothing.Apply(mesh, upTo);

            Assert.That(mesh.vertexCount, Is.EqualTo(corners), "corners that are alike are one");
            Assert.That(mesh.triangles.Length, Is.EqualTo(12));
            for (int i = 0; i < mesh.vertexCount; i++)
            {
                bool onTheRidge = Mathf.Abs(mesh.vertices[i].x) < 0.01f;
                float leans = Vector3.Angle(mesh.normals[i], Vector3.up);
                Assert.That(leans, Is.EqualTo(onTheRidge ? 15f - ridge : 15f).Within(0.1f), $"the corner at {mesh.vertices[i]}");
            }
            Object.DestroyImmediate(mesh);
        }

        [TestCase("Decor/sacrifice_table.glb", "Skull", 60f, 0.01f)]    // one in twenty, along the cut
        [TestCase("Treasures/ruby_brooch.glb", "GoZMesh", 50f, 0.05f)]  // nearly all of them; what is left lies in its deep creases
        public void AShapeThatCameCut_IsWholeNow(string file, string part, float upTo, float left)
        {
            Mesh[] shapes = AssetDatabase.LoadAllAssetsAtPath($"{PackedModels.Folder}/{file}").OfType<Mesh>().Where(m => m.name.StartsWith(part)).ToArray();
            Assert.That(shapes, Is.Not.Empty);
            foreach (Mesh shape in shapes)
            {
                Vector3[] places = shape.vertices, looks = shape.normals;
                int cut = Enumerable.Range(0, places.Length).GroupBy(i => places[i]).Count(there => there.Any(i => there.Any(j =>
                {
                    float apart = Vector3.Angle(looks[i], looks[j]);
                    return apart > 3f && apart < upTo * 0.8f;
                })));
                Assert.That((float)cut / places.Length, Is.LessThan(left), $"{shape.name}: share of its corners where the shading jumps");
            }
        }

        // A copy of a model, brought in by the package's own importer with the model's settings.
        private static string Unpacked(string path)
        {
            if (!AssetDatabase.IsValidFolder(Aside)) AssetDatabase.CreateFolder("Assets", Path.GetFileName(Aside));
            string copy = $"{Aside}/{Path.GetFileName(path)}";
            Assert.That(AssetDatabase.CopyAsset(path, copy), Is.True);
            AssetDatabase.ClearImporterOverride(copy);
            AssetImporter plain = AssetImporter.GetAtPath(copy);
            using (var from = new SerializedObject(AssetImporter.GetAtPath(path)))
            using (var to = new SerializedObject(plain))
            {
                foreach (string settings in new[] { "importSettings", "instantiationSettings" }) to.FindProperty(settings).boxedValue = from.FindProperty(settings).boxedValue;
                to.ApplyModifiedPropertiesWithoutUndo();
            }
            plain.SaveAndReimport();
            return copy;
        }

        // Everything in a model: what it is, its name, and the number by which prefabs and maps refer to it.
        private static List<string> Parts(string path) => AssetDatabase.LoadAllAssetsAtPath(path).Select(part =>
        {
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(part, out string _, out long number);
            return $"{part.GetType().Name} {part.name} {number}";
        }).ToList();
    }
}
