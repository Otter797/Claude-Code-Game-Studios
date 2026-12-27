using Gravelight.Config;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The fire of a hearth. The scanned fireplace comes with logs on a grate and nothing burning: here are a bed of embers to go under
    /// them, shaped and painted in code, and the logs' own material charred and glowing at its cracks. The flames over them are the moving
    /// picture that a torch has (see <see cref="Game.FlamePicture"/>).
    /// </summary>
    public static class HearthFire
    {
        /// <summary>The fireplace's id in the decor catalogue.</summary>
        public const string Piece = "fireplace";
        /// <summary>The name of its logs' material.</summary>
        public const string LogsNamed = "FirePlaceLogs";
        /// <summary>The fireplace as it stands in a room: how wide, high and deep it is, metres.</summary>
        public static readonly Vector3 Size = new Vector3(1.478f, 2.4f, 0.924f);
        /// <summary>Where the embers are saved.</summary>
        public const string EmbersPath = MadeModel.Folder + "/embers.prefab";

        private const string Materials = "Assets/Gravelight/Materials/Decor/";
        // Raised whenever the shape or the painting below changes, so that it is made again.
        private const string Stamp = "embers-v4", Painted = "embers-painted-v4";
        // The painting of the logs' glow repeats after so many metres, and has so many pieces of charred wood each way.
        private const float Tile = 0.3f;
        private const int Pieces = 15;
        // How wide, deep and high the bed is, metres, and how far a coal stands out of it: it covers the fireplace's own flat sheet of ashes.
        private const float Wide = 0.92f, Deep = 0.58f, High = 0.035f, Lump = 0.018f;
        private const float CoalsPerMetre = 27f;
        // How far below the bed's foot its rim goes, so that no light comes in under it.
        private const float Skirt = 0.013f;
        // How much brighter than white the hottest places glow: of the coals, and of the logs.
        private const float CoalGlow = 3f, LogGlow = 2.6f;

        /// <summary>
        /// What burns in the fireplace: its flames, its embers, and its light, which stands among the flames and in front of the logs, so
        /// that it leaves by the mouth. Places are given from the middle of the fireplace's foot, x to the right as one stands in it
        /// looking out, z to the front, metres.
        /// </summary>
        public static DecorFire Burning(float white)
        {
            Vector4 Flame(float x, float y, float z, float tall)
            {
                Vector3 at = Share(x, y, z);
                return new Vector4(at.x, at.y, at.z, tall);
            }
            return new DecorFire
            {
                At = Share(-0.05f, 0.42f, 0.27f), Lumens = 850f, Range = 8f, OwnLumens = 80f, Color = new Color(1f, 0.62f, 0.33f), Shadows = true,
                // Two behind the logs, beside each other, and a low one that licks round them from in front.
                Flames = new[] { Flame(-0.11f, 0.15f, 0.03f, 0.5f), Flame(0.15f, 0.15f, 0.05f, 0.46f), Flame(0.02f, 0.14f, 0.24f, 0.26f) },
                Embers = Embers(white), EmbersAt = Share(0.005f, 0.081f, 0.055f),
            };
        }

        private static Vector3 Share(float x, float y, float z) => new Vector3(x / Size.x + 0.5f, y / Size.y, z / Size.z + 0.5f);

        /// <summary>The bed of embers, made when missing or out of date. Null outside HDRP.</summary>
        public static GameObject Embers(float white)
        {
            Material coals = MadeSurface.Build(Materials + "Hearth_Embers.mat", MadeModel.Folder + "/embers", Painted, CoalAt, 1024, 640, new Vector2(Wide, Deep), TextureWrapMode.Clamp);
            if (coals == null) return null;
            Glow(coals, "embers_glow", CoalGlowAt, 1024, 640, white * CoalGlow, 0f);
            if (MadeModel.IsMade(EmbersPath, Stamp, out GameObject made)) return made;
            return MadeModel.SavePrefab(EmbersPath, Stamp,
                new MadeModel.Part("Embers", MadeModel.Save(Bed(), MadeModel.Folder + "/embers_mesh.asset"), new[] { coals }, Vector3.zero, Quaternion.identity, Vector3.one, casts: false));
        }

        /// <summary>The logs of <paramref name="fireplace"/> on fire: their own wood, charred, with embers in its cracks. Null when it has no such logs, or outside HDRP.</summary>
        public static Material Logs(GameObject fireplace, float white)
        {
            Material wood = ModelMaterials.Named(fireplace, LogsNamed);
            if (wood == null || !wood.HasProperty("baseColorTexture")) return null;
            Material logs = OakFurniture.LitAt(Materials + "Hearth_Logs.mat");
            if (logs == null) return null;
            void Take(string from, string to)
            {
                logs.SetTexture(to, wood.GetTexture(from));
                logs.SetTextureScale(to, wood.GetTextureScale(from));
                logs.SetTextureOffset(to, wood.GetTextureOffset(from));
            }
            Take("baseColorTexture", "_BaseColorMap");
            if (wood.HasProperty("normalTexture")) logs.SetTexture("_NormalMap", wood.GetTexture("normalTexture"));
            logs.SetColor("_BaseColor", new Color(0.085f, 0.072f, 0.064f));
            logs.SetFloat("_Smoothness", 0.15f);
            Glow(logs, "embers_logs", LogGlowAt, 512, 512, white * LogGlow, 1f / Tile);
            return logs;
        }

        // Lets a material glow as a picture says: where its own picture lies, or (perMetre > 0) laid on from all sides, so many to a metre.
        private static void Glow(Material material, string picture, System.Func<float, float, Color32> paint, int width, int height, float nits, float perMetre)
        {
            string path = $"{MadeModel.Folder}/{picture}.png";
            if (!ModelMaterials.IsMade(path, Painted))
            {
                var texels = new Color32[width * height];
                for (int i = 0; i < texels.Length; i++) texels[i] = paint((i % width + 0.5f) / width, (i / width + 0.5f) / height);
                ModelMaterials.SavePicture(path, texels, width, height, true, false, perMetre > 0f ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, Painted);
            }
            material.SetTexture("_EmissiveColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            material.SetColor("_EmissiveColor", new Color(nits, nits, nits, 1f));
            material.SetFloat("_UVEmissive", perMetre > 0f ? 5f : 0f);   // 5: from all sides
            if (perMetre > 0f) material.SetFloat("_TexWorldScaleEmissive", perMetre);
            ModelMaterials.Validate(material);
            EditorUtility.SetDirty(material);
        }

        // ---- The painting ----

        private static float Chance(int x, int y, int what)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + what * 1103515245);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        // Broken pieces laid close: how far a point is from the gap round its piece, 0 in the gap to 1 well inside, and a number of that
        // piece's own. One piece is about 1 across; they repeat after `ring` of them.
        private static float Broken(float x, float y, int ring, out float own)
        {
            float first = 9f, second = 9f;
            int left = Mathf.FloorToInt(x), below = Mathf.FloorToInt(y);
            own = 0f;
            for (int j = below - 1; j <= below + 1; j++)
                for (int i = left - 1; i <= left + 1; i++)
                {
                    int column = (i % ring + ring) % ring, row = (j % ring + ring) % ring;
                    float away = new Vector2(i + 0.05f + 0.9f * Chance(column, row, 0) - x, j + 0.05f + 0.9f * Chance(column, row, 1) - y).magnitude;
                    if (away < first)
                    {
                        second = first;
                        first = away;
                        own = Chance(column, row, 2);
                    }
                    else if (away < second) second = away;
                }
            return Mathf.Clamp01((second - first) * 1.25f);
        }

        /// <summary>What is at a point of the bed.</summary>
        private struct Spot
        {
            /// <summary>How high the heap is there, 0 at its rim to 1.</summary>
            public float Heap;
            /// <summary>How far inside a coal, 0 to 1; 0 as well where there is only ash.</summary>
            public float Inside;
            /// <summary>How hot it is, 0 to 1.</summary>
            public float Heat;
            /// <summary>Fine unevenness, 0 to 1.</summary>
            public float Grain;
        }

        // The bed at x, z metres from its middle: coals close together and hot under the logs, fewer and cold towards the rim, in fine ash.
        private static Spot SpotAt(float x, float z)
        {
            float N(float seed, float perMetre) => RingNoise.Layered(seed, x * perMetre + 60f, z * perMetre + 60f, 997, 997);
            float across = Mathf.Abs(2f * x / Wide), back = Mathf.Abs(2f * z / Deep);
            float outward = Mathf.Sqrt(Mathf.Sqrt(across * across * across * across + back * back * back * back)) + 0.3f * (N(6.7f, 14f) - 0.5f);
            // Pushed about, so that no two coals are of one shape or stand in a row.
            float cx = x * CoalsPerMetre + 1.6f * (N(1.9f, 22f) - 0.5f) + 60f, cz = z * CoalsPerMetre + 1.6f * (N(12.4f, 22f) - 0.5f) + 60f;
            float inside = Broken(cx, cz, 997, out float own), middle = 1f - MadeSurface.Ramp(0.42f, 0.97f, outward);
            bool ash = own > 0.25f + 0.85f * middle;
            float heat = middle * MadeSurface.Ramp(0.25f, 0.52f, N(8.1f, 11f)) * (ash ? 0.25f : 0.35f + 0.65f * Mathf.Repeat(own * 7.3f, 1f));
            return new Spot { Heap = 1f - MadeSurface.Ramp(0.5f, 0.96f, outward), Inside = ash ? 0f : inside, Heat = heat, Grain = N(5.3f, 160f) };
        }

        private static Spot SpotOf(float u, float v) => SpotAt((u - 0.5f) * Wide, (v - 0.5f) * Deep);

        // Black coals with ash on the tops of the colder ones, in pale ash.
        private static (Color32 colour, Color32 mask, float height) CoalAt(float u, float v)
        {
            Spot s = SpotOf(u, v);
            float coal = MadeSurface.Ramp(0.05f, 0.3f, s.Inside), dust = MadeSurface.Ramp(0.35f, 0.7f, s.Grain) * MadeSurface.Ramp(0.3f, 0.9f, s.Inside) * (1f - 0.8f * s.Heat);
            Vector3 black = Vector3.Lerp(new Vector3(0.12f, 0.1f, 0.095f), new Vector3(0.4f, 0.38f, 0.36f), dust), ash = new Vector3(0.37f, 0.345f, 0.325f);
            Vector3 colour = Vector3.Lerp(ash, black, coal) * (0.7f + 0.6f * s.Grain);
            return (MadeSurface.Stored(colour), new Color32(0, MadeSurface.Byte(0.5f + 0.5f * Mathf.Max(coal, 1f - s.Heap)), 0, MadeSurface.Byte(0.1f)), 0.007f * Mathf.Sqrt(s.Inside) + 0.002f * s.Grain);
        }

        // The hot coals glow through in patches, and warm the gaps round them.
        private static Color32 CoalGlowAt(float u, float v)
        {
            Spot s = SpotOf(u, v);
            float patch = MadeSurface.Ramp(0.32f, 0.72f, RingNoise.Layered(3.3f, u * Wide * 60f + 60f, v * Deep * 60f + 60f, 997, 997));
            float face = MadeSurface.Ramp(0f, 0.3f, s.Inside) * patch, gap = 0.55f * (1f - MadeSurface.Ramp(0f, 0.55f, s.Inside));
            return Shining(s.Heat * Mathf.Max(face, gap) * (0.6f + 0.7f * s.Grain));
        }

        // Most of a log is black. Where it burns, its charred pieces glow, one more than another, and their cracks a little brighter.
        private static Color32 LogGlowAt(float u, float v)
        {
            float N(float seed, int ring) => RingNoise.Layered(seed, u * ring, v * ring, ring, ring);
            float inside = Broken(u * Pieces + 0.9f * (N(2.2f, 12) - 0.5f), v * Pieces + 0.9f * (N(9.6f, 12) - 0.5f), Pieces, out float own);
            float burning = MadeSurface.Ramp(0.5f, 0.72f, N(4.4f, 4)), crack = 1f - MadeSurface.Ramp(0f, 0.25f, inside);
            return Shining(burning * Mathf.Max(0.85f * own * own * MadeSurface.Ramp(0.3f, 0.7f, N(5.7f, 24)), 0.6f * crack) * (0.4f + 1.1f * N(7.9f, 56)));
        }

        // The colour of what glows: deep red, and orange where it is hottest.
        private static Color32 Shining(float glow)
        {
            glow = Mathf.Clamp01(glow);
            Vector3 light = Vector3.Lerp(new Vector3(1f, 0.05f, 0.005f), new Vector3(1f, 0.38f, 0.075f), glow) * glow;
            byte Kept(float x) => MadeSurface.Byte(Mathf.LinearToGammaSpace(Mathf.Clamp01(x)));
            return new Color32(Kept(light.x), Kept(light.y), Kept(light.z), 255);
        }

        // ---- The bed ----

        // A low heap with a ragged rim, a point to every 7 mm; its lumps are the painting's coals.
        private static Mesh Bed()
        {
            const int across = 132, back = 83;
            var points = new Vector3[(across + 1) * (back + 1)];
            var laid = new Vector2[points.Length];
            var there = new bool[points.Length];
            for (int n = 0; n < points.Length; n++)
            {
                float u = (float)(n % (across + 1)) / across, v = (float)(n / (across + 1)) / back;
                Spot s = SpotOf(u, v);
                there[n] = s.Heap > 0f;
                float rim = MadeSurface.Ramp(0f, 0.12f, s.Heap);
                points[n] = new Vector3((u - 0.5f) * Wide, Mathf.Lerp(-Skirt, 0.002f, rim) + s.Heap * High + rim * (Lump * Mathf.Sqrt(s.Inside) + 0.004f * s.Grain), (v - 0.5f) * Deep);
                laid[n] = new Vector2(u, v);
            }
            var corners = new System.Collections.Generic.List<int>();
            for (int j = 0; j < back; j++)
                for (int i = 0; i < across; i++)
                {
                    int a = j * (across + 1) + i, b = a + 1, c = a + across + 1, d = c + 1;
                    if (there[a] || there[b] || there[c] || there[d]) corners.AddRange(new[] { a, c, b, b, c, d });
                }
            var bed = new Mesh { name = "embers", vertices = points, uv = laid };
            bed.SetTriangles(corners, 0);
            bed.RecalculateNormals();
            bed.RecalculateTangents();
            bed.RecalculateBounds();
            return bed;
        }
    }
}
