using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// What the winch is worked with, made here in code: the iron catch that lies across the spokes at the left end of its wheel, on a
    /// bracket on top of the post there, and the caps that shoe the ends of all its spokes. Both are drawn in the frame of who turns it, with
    /// 0 in the middle of the wheel: X to their right, Y up, Z away from them. They are put on when a raid begins, see <see cref="Gravelight.Loot.WinchRig"/>.
    /// </summary>
    public static class WinchCatch
    {
        /// <summary>Where they are saved.</summary>
        public const string CatchPath = MadeModel.Folder + "/winch_catch.prefab", CapsPath = MadeModel.Folder + "/winch_caps.prefab";

        private const string Stamp = "winch-catch-v2";
        // The post it stands on: its top, and its middle to the left.
        private const float PostTop = 0.2035f, PostAt = -0.3285f;
        // What the catch turns about.
        private static readonly Vector3 Pin = new Vector3(-0.318f, 0.226f, -0.022f);
        // The wheel: how far out its two crowns of spokes are, how many each has, and from where to where on a spoke its cap goes, and half as thick.
        private const float Crown = 0.25f, CapFrom = 0.281f, CapTo = 0.3055f, CapThick = 0.0153f;
        private const int Spokes = 8;

        /// <summary>The catch as it lies on a spoke, made when missing or out of date: "Bracket" stays, "CatchArm" and "CatchNose" turn about their own X.</summary>
        public static GameObject Build(bool force = false)
        {
            (Material iron, Material worn) = Irons();
            if (MadeModel.IsMade(CatchPath, Stamp, out GameObject made) && !force) return made;
            return MadeModel.SavePrefab(CatchPath, Stamp,
                new MadeModel.Part("Bracket", MadeModel.Save(Bracket(), MadeModel.Folder + "/winch_bracket.asset"), new[] { iron }, Vector3.zero, Quaternion.identity, Vector3.one),
                new MadeModel.Part("CatchArm", MadeModel.Save(Arm(), MadeModel.Folder + "/winch_catch_arm.asset"), new[] { iron }, Pin, Quaternion.identity, Vector3.one),
                new MadeModel.Part("CatchNose", MadeModel.Save(Nose(), MadeModel.Folder + "/winch_catch_nose.asset"), new[] { worn }, Pin, Quaternion.identity, Vector3.one));
        }

        /// <summary>The caps of all sixteen spokes, made when missing or out of date.</summary>
        public static GameObject BuildCaps(bool force = false)
        {
            Material worn = Irons().worn;
            if (MadeModel.IsMade(CapsPath, Stamp, out GameObject made) && !force) return made;
            var pen = new MeshPen();
            foreach (float side in new[] { -Crown, Crown })
                for (int k = 0; k < Spokes; k++)
                {
                    float a = 2f * Mathf.PI * k / Spokes;
                    Vector3 middle = Vector3.right * side, along = new Vector3(0f, Mathf.Sin(a), -Mathf.Cos(a));
                    pen.Rod(middle + along * CapFrom, middle + along * CapTo, CapThick, 0.0024f, 18);
                }
            return MadeModel.SavePrefab(CapsPath, "Caps", MadeModel.Save(pen.ToMesh("WinchCaps"), MadeModel.Folder + "/winch_caps.asset"), new[] { worn }, Quaternion.identity, Vector3.one, Stamp);
        }

        private static (Material iron, Material worn) Irons()
        {
            Strongbox.Build();   // whose iron this is
            // Where it is worn it is bright, but the candle is near: any paler, and nobody would see it shine when a spoke lifts it.
            return (AssetDatabase.LoadAssetAtPath<Material>(Strongbox.IronPath), Step1GreyboxMenu.MaterialAsset("Winch_Worn", new Color(0.21f, 0.195f, 0.175f), 0.85f, 0.45f));
        }

        // A plate nailed on the post, with two cheeks that hold the pin between them.
        private static Mesh Bracket()
        {
            var pen = new MeshPen();
            pen.Bar(new[] { new Vector3(PostAt, PostTop + 0.002f, -0.042f), new Vector3(PostAt, PostTop + 0.002f, 0.03f) }, Vector3.up, 0.052f, 0.004f, 0.0012f);
            foreach (float x in new[] { Pin.x - 0.0085f, Pin.x + 0.0085f })
                pen.Board(new Vector3(x, PostTop + 0.003f, Pin.z), Vector3.forward, Vector3.up, 0.0045f, 0.0009f,
                    (0f, -0.018f, 0.018f), (0.016f, -0.0155f, 0.0155f), (0.025f, -0.013f, 0.013f), (0.031f, -0.0085f, 0.0085f), (0.034f, -0.003f, 0.003f));
            pen.Rod(Pin + Vector3.left * 0.0145f, Pin + Vector3.right * 0.0145f, 0.0042f, 0.0006f, 12);
            foreach (float side in new[] { -1f, 1f }) pen.Rod(Pin + Vector3.right * (side * 0.0105f), Pin + Vector3.right * (side * 0.0165f), 0.0078f, 0.0016f, 14);
            foreach (float x in new[] { PostAt - 0.019f, PostAt + 0.019f })
                pen.Rod(new Vector3(x, PostTop + 0.003f, 0.02f), new Vector3(x, PostTop + 0.0068f, 0.02f), 0.0052f, 0.0018f, 12);
            return pen.ToMesh("WinchBracket");
        }

        // A flat bar that was bent over at the smithy: from the pin it goes out to the spokes and turns across them.
        private static Mesh Arm()
        {
            var pen = new MeshPen();
            pen.Bar(new List<Vector3>
            {
                new Vector3(0f, -0.001f, 0.03f), new Vector3(0f, 0f, 0f), new Vector3(0.001f, 0.0015f, -0.05f), new Vector3(0.005f, 0.0025f, -0.095f),
                new Vector3(0.0135f, 0.0005f, -0.135f), new Vector3(0.0255f, -0.0035f, -0.159f), new Vector3(0.041f, -0.0055f, -0.1705f), new Vector3(0.052f, -0.006f, -0.1735f),
            }, Vector3.up, 0.011f, 0.019f, 0.0022f);
            return pen.ToMesh("WinchCatchArm");
        }

        // Its nose, which the spokes have worn bright: broader than the bar, its end hammered up.
        private static Mesh Nose()
        {
            var pen = new MeshPen();
            pen.Bar(new List<Vector3>
            {
                new Vector3(0.031f, -0.006f, -0.173f), new Vector3(0.045f, -0.0062f, -0.1745f), new Vector3(0.068f, -0.006f, -0.1745f), new Vector3(0.086f, -0.0052f, -0.174f),
                new Vector3(0.097f, -0.002f, -0.1735f), new Vector3(0.104f, 0.004f, -0.173f),
            }, Vector3.up, 0.0165f, 0.0215f, 0.0032f);
            return pen.ToMesh("WinchCatchNose");
        }
    }
}
