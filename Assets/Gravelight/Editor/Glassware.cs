using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Glass, and two models whose glass came out of the importer as something else. The wooden lantern's panes are
    /// marked see-through, but the picture on them holds no cover, only black where a pane is clean and grey where
    /// dust lies: they drew as black boards with the candle hidden behind them. The hourglass's bulbs are marked as
    /// letting light through, which the importer does not carry over, on one material with the turned wood: they
    /// drew as black marble. This writes a picture of the panes' dust with its cover, a copy of the hourglass whose
    /// bulbs are a part of their own, and a glass material for each; the downloaded files are untouched. (Wooden
    /// Lantern 01 is Poly Haven CC0; the hourglass is from a CC-BY set: see CREDITS.md.)
    /// </summary>
    public static class Glassware
    {
        private const string Made = MadeModel.Folder;
        private const string Materials = "Assets/Gravelight/Materials/Decor";
        private const string PanePicture = "Assets/Gravelight/Models/DecorPH/wooden_lantern_01/textures/wooden_lantern_01_glass_diff_1k.jpg";
        private const string DustPicture = Made + "/wooden_lantern_glass.png";
        private const string StudyProps = "Assets/Gravelight/Models/Decor/study_props.glb";
        private const string HourglassMaterial = "Hour_Glass";
        // Raised whenever a recipe below changes, so what it makes is made again.
        private const string PaneStamp = "lantern-panes-v1", HourglassMesh = "hourglass_v1";

        /// <summary>Where the hourglass with bulbs of its own is saved.</summary>
        public const string HourglassPath = Made + "/hourglass.prefab";

        /// <summary>How bright, of 255, the lantern's picture is at most where a pane is clean, and at least where dust covers it.</summary>
        public const int CleanBelow = 24, DustyAbove = 66;
        /// <summary>How much of what lies behind it a clean pane and one thick with dust hide, 0..1.</summary>
        public const float CleanCover = 0.03f, DustCover = 0.6f;
        private static readonly Color32 Dust = new Color32(122, 112, 98, 255);
        // How much of the hourglass's own glass picture (smears, and sand against the lower bulb) is kept: its bulbs are
        // two shells thick, so it is looked through four times.
        private const float BulbCover = 0.25f;

        /// <summary>
        /// The lantern's panes from the picture their maker painted: dust-coloured all over, hiding little where the
        /// picture is black (clean glass) and most where it is grey (dust in the corners). Smears between the two are
        /// kept faint.
        /// </summary>
        public static Color32[] Panes(Color32[] picture)
        {
            var panes = new Color32[picture.Length];
            for (int i = 0; i < panes.Length; i++)
            {
                float dust = Mathf.InverseLerp(CleanBelow, DustyAbove, (picture[i].r + picture[i].g + picture[i].b) / 3f);
                panes[i] = new Color32(Dust.r, Dust.g, Dust.b, (byte)Mathf.RoundToInt(255f * Mathf.Lerp(CleanCover, DustCover, dust * dust)));
            }
            return panes;
        }

        /// <summary>The glass for the wooden lantern's panes (both sizes of the model share one layout). Null when its picture is not in the project.</summary>
        public static Material LanternPanes(bool force = false)
        {
            if (!File.Exists(PanePicture)) return null;
            if (force || !ModelMaterials.IsMade(DustPicture, PaneStamp))
            {
                var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    if (!picture.LoadImage(File.ReadAllBytes(PanePicture)))
                    {
                        Debug.LogError("[Gravelight] The lantern's picture of its panes could not be read; they are left as they were.");
                        return null;
                    }
                    ModelMaterials.SavePicture(DustPicture, Panes(picture.GetPixels32()), picture.width, picture.height, true, true, TextureWrapMode.Repeat, PaneStamp);
                }
                finally
                {
                    Object.DestroyImmediate(picture);
                }
            }
            return Glass("Lantern_Glass", AssetDatabase.LoadAssetAtPath<Texture2D>(DustPicture), Color.white, 0.85f, true);
        }

        /// <summary>
        /// A glass material called <paramref name="name"/>: see-through, seen from both sides, and casting no shadow (a
        /// pane is drawn into shadows as if it were a board).
        /// </summary>
        /// <param name="picture">What is on the glass, its alpha how much it hides; null for clean glass.</param>
        /// <param name="tint">Multiplies the picture; its alpha is how much clean glass hides.</param>
        /// <param name="lightThrough">True to light the glass from whichever side the light is on, so that dust glows with a flame behind it.</param>
        public static Material Glass(string name, Texture2D picture, Color tint, float smoothness, bool lightThrough = false)
        {
            Shader lit = Shader.Find("HDRP/Lit");
            if (lit == null) return null;
            ModelMaterials.Folder(Materials);
            string path = $"{Materials}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = lit;
            mat.SetTexture("_BaseColorMap", picture);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_SurfaceType", 1f);
            mat.SetFloat("_BlendMode", 0f);
            mat.SetFloat("_DoubleSidedEnable", 1f);
            if (lightThrough) mat.SetFloat("_DoubleSidedNormalMode", 2f);   // 2 = the far side keeps its own facing, so it is lit from behind
            HDMaterial.ValidateMaterial(mat);
            mat.SetShaderPassEnabled("ShadowCaster", false);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// The study set's hourglass with its bulbs a part of their own and of glass, made when missing or out of date.
        /// Null when the set is not in the project or has no such hourglass (the caller then uses the set as it is).
        /// </summary>
        public static GameObject Hourglass(bool force = false)
        {
            string meshPath = Made + "/hourglass_mesh.asset";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HourglassPath);
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            var set = AssetDatabase.LoadAssetAtPath<GameObject>(StudyProps);
            Material wood = set != null ? ModelMaterials.Named(set, HourglassMaterial) : null;
            var picture = wood != null && wood.HasProperty("baseColorTexture") ? wood.GetTexture("baseColorTexture") as Texture2D : null;
            if (picture == null) return null;
            Material glass = Glass("Hourglass_Glass", picture, new Color(1f, 1f, 1f, BulbCover), 0.95f);
            if (!force && prefab != null && saved != null && saved.name == HourglassMesh) return prefab;

            MeshFilter source = null;
            foreach (MeshFilter f in set.GetComponentsInChildren<MeshFilter>(true))
                if (f.sharedMesh != null && f.TryGetComponent(out MeshRenderer r) && r.sharedMaterial == wood) source = f;
            if (source == null) return null;
            Color32[] texels = ModelMaterials.Texels(picture);
            int w = picture.width, h = picture.height;
            Mesh parted = PartGlass(source.sharedMesh, uv =>
                texels[Mathf.Clamp((int)(Mathf.Repeat(uv.y, 1f) * h), 0, h - 1) * w + Mathf.Clamp((int)(Mathf.Repeat(uv.x, 1f) * w), 0, w - 1)].a < 128);
            if (parted == null)
            {
                Debug.LogError("[Gravelight] The hourglass has no part its picture calls clear (has the model changed?); it is left as it was.");
                return null;
            }

            parted.name = HourglassMesh;
            saved = MadeModel.Save(parted, meshPath);
            var root = new GameObject("hourglass");
            try
            {
                var part = new GameObject("Hourglass");
                part.transform.SetParent(root.transform, false);
                part.transform.localRotation = source.transform.rotation;   // the set's own turn and size stand it up
                part.transform.localScale = source.transform.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = saved;
                part.AddComponent<MeshRenderer>().sharedMaterials = new[] { wood, glass };
                return PrefabUtility.SaveAsPrefabAsset(root, HourglassPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// A copy of <paramref name="source"/> in two parts: first everything solid, then the glass. The glass is each
        /// separate piece of the mesh (faces joined by a corner) with more than half its faces where
        /// <paramref name="clear"/> says the picture is clear, taken whole. Null when there is no such piece or
        /// nothing else.
        /// </summary>
        public static Mesh PartGlass(Mesh source, System.Func<Vector2, bool> clear)
        {
            Vector3[] points = source.vertices;
            Vector2[] uv = source.uv;
            int[] corners = source.triangles;
            if (points.Length == 0 || uv.Length != points.Length) return null;

            int[] pieces = MadeModel.Pieces(points, corners);
            var faces = new Dictionary<int, (int all, int clear)>();
            for (int t = 0; t + 2 < corners.Length; t += 3)
            {
                int piece = pieces[corners[t]];
                faces.TryGetValue(piece, out (int all, int clear) n);
                bool seen = clear((uv[corners[t]] + uv[corners[t + 1]] + uv[corners[t + 2]]) / 3f);
                faces[piece] = (n.all + 1, n.clear + (seen ? 1 : 0));
            }
            var solid = new List<int>(corners.Length);
            var glass = new List<int>();
            for (int t = 0; t + 2 < corners.Length; t += 3)
            {
                (int all, int clear) n = faces[pieces[corners[t]]];
                List<int> part = n.clear * 2 > n.all ? glass : solid;
                part.Add(corners[t]);
                part.Add(corners[t + 1]);
                part.Add(corners[t + 2]);
            }
            if (glass.Count == 0 || solid.Count == 0) return null;
            Mesh parted = Object.Instantiate(source);
            parted.subMeshCount = 2;
            parted.SetTriangles(solid, 0);
            parted.SetTriangles(glass, 1);
            return parted;
        }
    }
}
