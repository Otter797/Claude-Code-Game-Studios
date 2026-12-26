using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Gravelight.EditorTools.MadeSurface;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The ice of a frost nova, made here in code: three clusters of crystals with flat sides and uneven points that stand on
    /// y = 0 (their roots go under it, so that one may lean), and the frost they leave on the floor. (A smooth ball that grew
    /// round the wizard stood in for them.)
    /// </summary>
    public static class IceShards
    {
        private const string Pictures = "Assets/Gravelight/Textures/Vfx/", Materials = "Assets/Gravelight/Resources/Fx/";
        // Raised whenever the shapes or the pictures below change.
        private const string ShapeStamp = "ice-v1", IceStamp = "ice-look-v3", FrostStamp = "frost-look-v7";
        private const int Clusters = 3, Sides = 6;
        private const int IceSize = 512, FrostSize = 2048;
        // How far under the floor its roots go, for a cluster one high.
        private const float Roots = 0.3f;
        // How bright the light in the ice is, for white.
        private const float Glow = 0.12f;

        /// <summary>The clusters, each one metre high.</summary>
        public static GameObject[] Build(bool force = false)
        {
            Material ice = Ice();
            var made = new GameObject[Clusters];
            for (int i = 0; i < Clusters; i++)
            {
                string path = $"{MadeModel.Folder}/ice_{(char)('a' + i)}.prefab";
                if (!force && MadeModel.IsMade(path, ShapeStamp, out made[i])) continue;
                Mesh mesh = MadeModel.Save(Cluster(i), $"{MadeModel.Folder}/ice_{(char)('a' + i)}_mesh.asset");
                made[i] = MadeModel.SavePrefab(path, "Ice", mesh, new[] { ice }, Quaternion.identity, Vector3.one, ShapeStamp);
            }
            return made;
        }

        /// <summary>One cluster: a tall crystal in the middle and smaller ones that lean away from it.</summary>
        public static Mesh Cluster(int kind)
        {
            var chance = new System.Random(4711 + kind * 97);
            float Some(float from, float to) => Mathf.Lerp(from, to, (float)chance.NextDouble());
            var pen = new MeshPen();
            Crystal(pen, chance, Vector3.zero, Quaternion.Euler(Some(-5f, 5f), 0f, Some(-5f, 5f)), 1f, 0.12f);
            int around = 5 + kind;
            for (int i = 0; i < around; i++)
            {
                float turn = (i + Some(-0.3f, 0.3f)) * 360f / around, tall = Some(0.3f, 0.78f);
                Quaternion away = Quaternion.Euler(0f, turn, 0f);
                Crystal(pen, chance, away * Vector3.forward * Some(0.1f, 0.2f), away * Quaternion.Euler(Some(14f, 42f), 0f, Some(-10f, 10f)), tall, Mathf.Lerp(0.055f, 0.1f, tall));
            }
            return pen.ToMesh("Ice" + kind);
        }

        // A crystal: uneven flat sides, a little slimmer at the shoulder, and a point that is off its middle.
        private static void Crystal(MeshPen pen, System.Random chance, Vector3 at, Quaternion lean, float tall, float thick)
        {
            float Some(float from, float to) => Mathf.Lerp(from, to, (float)chance.NextDouble());
            Vector3[] foot = new Vector3[Sides], shoulder = new Vector3[Sides];
            float skew = Some(0f, 60f);
            for (int k = 0; k < Sides; k++)
            {
                Vector3 side = Quaternion.Euler(0f, skew + (k + Some(-0.22f, 0.22f)) * 360f / Sides, 0f) * Vector3.forward * (thick * Some(0.78f, 1.12f));
                foot[k] = at + lean * (side + Vector3.down * Roots);
                shoulder[k] = at + lean * (side * Some(0.72f, 0.86f) + Vector3.up * (tall * Some(0.58f, 0.8f)));
            }
            Vector3 point = at + lean * new Vector3(Some(-0.3f, 0.3f) * thick, tall, Some(-0.3f, 0.3f) * thick);
            for (int k = 0; k < Sides; k++)
            {
                int n = (k + 1) % Sides;
                Vector3 middle = (foot[k] + foot[n] + shoulder[k] + shoulder[n]) * 0.25f, outward = middle - (at + lean * Vector3.up * Vector3.Dot(Quaternion.Inverse(lean) * (middle - at), Vector3.up));
                // Two flat halves: four corners of an uneven side are seldom in one plane.
                pen.Face(outward, foot[k], foot[n], shoulder[n]);
                pen.Face(outward, foot[k], shoulder[n], shoulder[k]);
                pen.Face(outward, shoulder[k], shoulder[n], point);
            }
        }

        private static Material Ice()
        {
            StrokeSheet cracks = null, veils = null;
            (Color32, Color32, float) At(float u, float v)
            {
                if (cracks == null) (cracks, veils) = Cracks();
                return IceAt(u, v, cracks.At(u, v), veils.At(u, v));
            }
            Material ice = MadeSurface.Build(Materials + "Fx_Ice.mat", Pictures + "ice", IceStamp, At, IceSize, IceSize, Vector2.one * 0.6f, TextureWrapMode.Repeat);
            if (ice == null) return null;
            // Magic ice has some light in it: its own colours, faintly.
            ice.SetTexture("_EmissiveColorMap", ice.GetTexture("_BaseColorMap"));
            ice.SetColor("_EmissiveColor", new Color(0.55f, 0.85f, 1f) * Glow);
            ice.SetFloat("_EmissiveExposureWeight", 0f);
            UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(ice);
            EditorUtility.SetDirty(ice);
            return ice;
        }

        // Cracks: straight for a way, then off at an angle, with side cracks. Each is the edge of a break that goes on into the ice at one side of it, seen as a veil.
        private static (StrokeSheet lines, StrokeSheet veils) Cracks()
        {
            var chance = new System.Random(2203);
            float Some(float from, float to) => Mathf.Lerp(from, to, (float)chance.NextDouble());
            StrokeSheet lines = new StrokeSheet(IceSize, true), veils = new StrokeSheet(IceSize, true);
            void Break(Vector2 at, float heading, float left, float bold)
            {
                Vector2 veil = Turned(heading + 90f) * Some(0.012f, 0.03f) * (chance.Next(2) * 2 - 1);
                while (left > 0f)
                {
                    float step = Some(0.03f, 0.11f);
                    Vector2 to = at + Turned(heading) * step;
                    float next = bold * Some(0.72f, 0.95f);
                    lines.Line(at, to, new Vector2(1.1f * bold, 1.1f * next), new Vector2(bold, next));
                    for (int i = 1; i <= 6; i++) veils.Line(at + veil * i / 6f, to + veil * i / 6f, Vector2.one * 2.6f, new Vector2(bold, next) * (0.5f * (1f - i / 7f)));
                    if (bold > 0.5f && chance.NextDouble() < 0.4) Break(to, heading + Some(28f, 70f) * (chance.Next(2) * 2 - 1), left * 0.5f, bold * 0.6f);
                    heading += Some(-26f, 26f);
                    at = to;
                    bold = next;
                    left -= step;
                }
            }
            for (int i = 0; i < 9; i++) Break(new Vector2(Some(0f, 1f), Some(0f, 1f)), Some(0f, 360f), Some(0.2f, 0.6f), Some(0.75f, 1f));
            return (lines, veils);
        }

        // Which way is so many degrees to the right of up.
        private static Vector2 Turned(float degrees) => new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad));

        // The ice at a point of its picture, which repeats: clear blue with white cracks and clouds of small air in it.
        private static (Color32 colour, Color32 mask, float height) IceAt(float u, float v, float crack, float veil)
        {
            float clouds = RingNoise.Layered(3.7f, u * 4f, v * 3f, 4, 3), drawn = RingNoise.Layered(11.2f, u * 14f, v * 3f, 14, 3), fine = RingNoise.Layered(19.9f, u * 60f, v * 60f, 60, 60);
            float bubble = RingNoise.Pocks(u, v, 40, 0.3f, 900) * Ramp(0.42f, 0.6f, clouds), air = Ramp(0.5f, 0.76f, clouds) * (0.5f + 0.5f * fine);
            Vector3 colour = Vector3.Lerp(new Vector3(0.33f, 0.5f, 0.6f), new Vector3(0.6f, 0.77f, 0.85f), drawn);
            colour = Vector3.Lerp(colour, new Vector3(0.9f, 0.95f, 0.98f), Mathf.Clamp01(0.7f * air + crack + 0.65f * veil + 0.5f * bubble));
            colour *= 0.94f + 0.12f * fine;
            return (Stored(colour), new Color32(0, 255, 0, Byte(0.93f - 0.35f * air - 0.4f * crack)), 0.0018f * (drawn - 0.5f) + 0.0004f * (fine - 0.5f) - 0.0009f * crack);
        }

        /// <summary>The frost it leaves on the floor: a round picture with nothing at its rim, or null outside HDRP.</summary>
        public static Material Frost()
        {
            StrokeSheet needles = null;
            (Color32, Color32, float) At(float u, float v) => FrostAt(u, v, (needles ??= Needles()).At(u, v));
            Material frost = MadeSurface.Build(Materials + "Fx_Frost.mat", Pictures + "frost", FrostStamp, At, FrostSize, FrostSize, Vector2.one * 7f, TextureWrapMode.Clamp, cover: true, maps: MadeSurface.Maps.None);
            if (frost == null) return null;
            frost.SetFloat("_SurfaceType", 1f);
            frost.SetFloat("_BlendMode", 0f);
            frost.SetFloat("_EnableBlendModePreserveSpecularLighting", 0f);   // or the bare floor round it shines too, in a square
            frost.SetFloat("_Smoothness", 0.5f);
            UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(frost);
            EditorUtility.SetDirty(frost);
            return frost;
        }

        // Ferns of frost, so close together that they make one lace, growing away from the middle: a stem that bends a little, and needles off both its sides.
        // (Fewer and longer ones looked like straw on a floor of boards.)
        private static StrokeSheet Needles()
        {
            var chance = new System.Random(808);
            float Some(float from, float to) => Mathf.Lerp(from, to, (float)chance.NextDouble());
            var sheet = new StrokeSheet(FrostSize, false);
            for (int i = 0; i < 15000; i++)
            {
                // Most are as long as a finger, a few as long as a hand.
                float round = Some(0f, 360f), heading = round + Some(-60f, 60f), bend = Some(-4f, 4f), tall = Mathf.Lerp(0.005f, 0.026f, Mathf.Pow(Some(0f, 1f), 2f));
                Vector2 at = new Vector2(0.5f, 0.5f) + Turned(round) * Mathf.Sqrt(Some(0.012f, 0.215f));
                int steps = Mathf.Max(3, Mathf.RoundToInt(tall / 0.0022f));
                float bold = Some(0.25f, 1f), slim = Some(0.22f, 0.36f), open = Some(48f, 64f);
                for (int s = 0; s < steps; s++)
                {
                    float left = 1f - s / (float)steps;
                    Vector2 to = at + Turned(heading) * (tall / steps);
                    sheet.Line(at, to, Vector2.one * (0.3f + 0.45f * left), Vector2.one * bold);
                    foreach (float side in new[] { -1f, 1f })
                        sheet.Line(at, at + Turned(heading + side * open + Some(-6f, 6f)) * (tall * slim * Mathf.Pow(left, 0.6f) * Some(0.45f, 1f)), new Vector2(0.42f, 0.1f), new Vector2(bold * 0.8f, bold * 0.25f));
                    heading += bend + Some(-2.5f, 2.5f);
                    at = to;
                }
            }
            return sheet;
        }

        // The frost at a point of its picture: a cold white film, thick at the ring, with faint ferns and bright grains in it, that goes out in grains at its middle and its rim.
        private static (Color32 colour, Color32 mask, float height) FrostAt(float u, float v, float needle)
        {
            float r = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
            if (r > 0.995f) return (new Color32(210, 230, 242, 0), default, 0f);
            float patches = RingNoise.Layered(5.5f, u * 11f, v * 11f, 997, 997), fine = RingNoise.Layered(12.4f, u * 110f, v * 110f, 997, 997);
            float grain = Ramp(0.5f, 0.78f, RingNoise.Layered(23.1f, u * 430f, v * 430f, 997, 997));
            float edge = r + 0.34f * (patches - 0.5f) + 0.16f * (fine - 0.5f) + 0.05f * (0.5f - grain), ferns = 0.03f * needle;
            float there = Ramp(0.14f, 0.36f, edge + ferns) * (1f - Ramp(0.74f, 0.95f, edge - ferns)) * (1f - Ramp(0.93f, 0.99f, r));
            float film = Ramp(0.2f, 0.62f, patches) * (0.45f + 0.7f * fine);
            Color32 stored = Stored(Vector3.Lerp(new Vector3(0.55f, 0.715f, 0.85f), new Vector3(0.915f, 0.975f, 1f), Mathf.Clamp01(0.3f * needle + 0.5f * grain)));
            stored.a = Byte(there * Mathf.Clamp01(0.36f + 0.38f * film + 0.12f * needle + 0.16f * grain));
            return (stored, default, 0f);
        }
    }
}
