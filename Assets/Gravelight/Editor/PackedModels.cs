using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravelight.ModelImport;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Sees to it that every downloaded model (.glb) comes into the project with its pictures packed for the graphics card, see
    /// <see cref="PackedGlbImporter"/>. The maps' builder asks for it, so a new model needs nothing done by hand.
    /// </summary>
    public static class PackedModels
    {
        /// <summary>Where the downloaded models lie.</summary>
        public const string Folder = "Assets/Gravelight/Models";

        // What both importers call their settings: how a model is read, and what is made of it.
        private const string Reading = "importSettings", Building = "instantiationSettings";

        // Shapes that came with their shading broken: which begin with this name, and up to what bend it should run on, degrees.
        private static readonly Dictionary<string, (string part, float upTo)[]> Broken = new Dictionary<string, (string, float)[]>
        {
            ["Decor/sacrifice_table.glb"] = new[] { ("Skull", 60f) },         // cut from the brow to the nape, along a cut in their picture
            ["Treasures/ruby_brooch.glb"] = new[] { ("GoZMesh", 50f) },       // its gold came in facets; the stones are cut ones, and keep theirs
        };

        /// <summary>Every downloaded model, by its path.</summary>
        public static IEnumerable<string> All() =>
            Directory.GetFiles(Folder, "*.glb", SearchOption.AllDirectories).Select(f => f.Replace('\\', '/')).OrderBy(f => f, System.StringComparer.Ordinal);

        /// <summary>Turns every model over to the packing importer that is not with it yet. Returns how many that were; it costs next to nothing when there are none.</summary>
        public static int PackAll()
        {
            int turned = All().Count(Turn);
            foreach (string path in All()) Smoothed(path);
            if (turned > 0) Debug.Log($"[Gravelight] The pictures of {turned} models are packed for the graphics card now.");
            return turned;
        }

        // Tells a model's importer which of its shapes to shade smoothly, when it was not told yet or told otherwise.
        private static void Smoothed(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is PackedGlbImporter importer)) return;
            Broken.TryGetValue(path.Substring(Folder.Length + 1), out (string part, float upTo)[] wanted);
            int many = wanted?.Length ?? 0;
            using var settings = new SerializedObject(importer);
            SerializedProperty list = settings.FindProperty("smoothed");
            list.arraySize = many;
            for (int i = 0; i < many; i++)
            {
                SerializedProperty shape = list.GetArrayElementAtIndex(i);
                shape.FindPropertyRelative(nameof(PackedGlbImporter.Smooth.Part)).stringValue = wanted[i].part;
                shape.FindPropertyRelative(nameof(PackedGlbImporter.Smooth.UpTo)).floatValue = wanted[i].upTo;
            }
            if (settings.ApplyModifiedPropertiesWithoutUndo()) importer.SaveAndReimport();
        }

        /// <summary>For the command line: what <see cref="PackAll"/> does, without a map built.</summary>
        public static void FromCommandLine() => PackAll();

        /// <summary>Turns the model at <paramref name="path"/> over to the packing importer, with the settings it had. False when it was with it already.</summary>
        public static bool Turn(string path)
        {
            AssetImporter before = AssetImporter.GetAtPath(path);
            if (before == null || before is PackedGlbImporter) return false;
            object reading, building;
            using (var had = new SerializedObject(before))
            {
                reading = had.FindProperty(Reading)?.boxedValue;
                building = had.FindProperty(Building)?.boxedValue;
            }
            AssetDatabase.SetImporterOverride<PackedGlbImporter>(path);
            AssetImporter packing = AssetImporter.GetAtPath(path);
            using var has = new SerializedObject(packing);
            if (reading != null) has.FindProperty(Reading).boxedValue = reading;
            if (building != null) has.FindProperty(Building).boxedValue = building;
            if (has.ApplyModifiedPropertiesWithoutUndo()) packing.SaveAndReimport();
            return true;
        }
    }
}
