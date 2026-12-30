using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Spring shears, made here in code: two blades at the ends of one strip of iron that is bent to a bow, as every house had them. The
    /// player feels the cords of a trap with them and cuts them. The fist that holds them is at 0, their points are up +Y, and they open
    /// along X. Each half turns about the far end of the bow: its parts, "LeftArm" and "LeftBlade", "RightArm" and "RightBlade", have their place there.
    /// </summary>
    public static class SpringShears
    {
        /// <summary>Where they are saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/spring_shears.prefab";
        /// <summary>From the fist to the points, metres.</summary>
        public const float Long = 0.178f;

        private const string Stamp = "spring-shears-v2";
        // The bow: where its middle is, its radius, and how far round each half of it goes, degrees; and the strip, metres.
        private const float BowAt = -0.067f, BowRadius = 0.019f, BowFrom = -90f, BowTo = 50f, StripWide = 0.0085f, StripThick = 0.0028f, StripCut = 0.0007f;
        // The blades: where they begin, how long and how thick they are, and how far each lies off the middle, so that they pass each other.
        private const float BladeFrom = 0.04f, BladeThick = 0.0017f, BladeOff = 0.00095f;
        private const float Hinge = BowAt - BowRadius;

        /// <summary>The shears, made when missing or out of date.</summary>
        public static GameObject Build(bool force = false)
        {
            Strongbox.Build();   // whose iron this is
            Material iron = AssetDatabase.LoadAssetAtPath<Material>(Strongbox.IronPath), steel = Step1GreyboxMenu.MaterialAsset("Shears_Steel", new Color(0.6f, 0.57f, 0.53f), 0.8f, 0.42f);
            if (MadeModel.IsMade(PrefabPath, Stamp, out GameObject made) && !force) return made;
            var parts = new List<MadeModel.Part>();
            foreach (float side in new[] { -1f, 1f })
            {
                string name = side < 0f ? "Left" : "Right";
                parts.Add(new MadeModel.Part(name + "Arm", MadeModel.Save(Arm(side), $"{MadeModel.Folder}/spring_shears_{name.ToLowerInvariant()}_arm.asset"), new[] { iron }, Vector3.up * Hinge, Quaternion.identity, Vector3.one));
                parts.Add(new MadeModel.Part(name + "Blade", MadeModel.Save(Blade(side), $"{MadeModel.Folder}/spring_shears_{name.ToLowerInvariant()}_blade.asset"), new[] { steel }, Vector3.up * Hinge, Quaternion.identity, Vector3.one));
            }
            return MadeModel.SavePrefab(PrefabPath, Stamp, parts.ToArray());
        }

        // Half of the bow and what the hand is about.
        private static Mesh Arm(float side)
        {
            var pen = new MeshPen();
            const int Bends = 14;
            var path = new List<Vector3>();
            for (int i = 0; i <= Bends; i++)
            {
                float a = Mathf.Lerp(BowFrom, BowTo, i / (float)Bends) * Mathf.Deg2Rad;
                path.Add(new Vector3(side * Mathf.Cos(a) * BowRadius, BowAt + Mathf.Sin(a) * BowRadius - Hinge, 0f));
            }
            foreach (Vector2 p in new[] { new Vector2(0.0109f, -0.042f), new Vector2(0.0104f, -0.02f), new Vector2(0.0102f, 0.015f), new Vector2(0.0099f, 0.045f), new Vector2(0.0092f, 0.053f) })
                path.Add(new Vector3(side * p.x, p.y - Hinge, 0f));
            pen.Bar(path, Vector3.forward, StripThick, StripWide, StripCut);
            return pen.ToMesh("ShearsArm");
        }

        // A blade: its cutting edge goes a little past the middle, its back runs in a curve to the point.
        private static Mesh Blade(float side)
        {
            var pen = new MeshPen();
            pen.Board(new Vector3(0f, BladeFrom - Hinge, side * BladeOff), Vector3.right * side, Vector3.up, BladeThick, 0.0005f,
                (0f, 0.0062f, 0.0118f), (0.007f, 0.003f, 0.0132f), (0.013f, -0.0028f, 0.0138f), (0.045f, -0.0032f, 0.0132f), (0.078f, -0.003f, 0.0112f),
                (0.105f, -0.0026f, 0.008f), (0.126f, -0.002f, 0.0042f), (Long - BladeFrom, -0.0012f, 0.0006f));
            return pen.ToMesh("ShearsBlade");
        }
    }
}
