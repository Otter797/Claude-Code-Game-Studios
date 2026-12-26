using System.Collections.Generic;
using System.IO;
using System.Text;
using Gravelight.Config;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Cuts the dire wolf's fur into tufts. The model's fur is a shell of some 2,700 cards, each showing one
    /// painted tuft of light strands on a grey ground, and the download has no cut-out for them: every card
    /// drew as a solid grey plate and the wolf looked shingled. This finds the strands in the picture (lighter
    /// than the card around them), keeps each card where its strands lie thick and clears the rest, then writes
    /// the cut picture and a copy of the fur's material that draws through it. <see cref="ModelAssets"/> hands
    /// that material to the hound and to the ranger's wolf as a swap, so the download itself is untouched.
    /// <example><code>
    /// hound.ModelSwaps = HoundFur.Swaps();   // null when the wolf model is not in this copy of the project
    /// </code></example>
    /// </summary>
    public static class HoundFur
    {
        public const string Picture = "Assets/Gravelight/Models/DireWolf/textures/MI_Wolf_Fur_baseColor.png";
        public const string CutPicture = "Assets/Gravelight/Textures/Enemies/hound_fur_cut.png";
        public const string CutMaterial = "Assets/Gravelight/Materials/Enemies/Hound_Fur.mat";
        /// <summary>The fur material's name in the model (the body's is MI_Wolf).</summary>
        public const string FurMaterial = "MI_Wolf_Fur";
        /// <summary>A texel of the cut picture is drawn where its cover is at least this.</summary>
        public const float Cutoff = 0.5f;

        // A strand is lighter than the card around it: "around" is a patch this share of the tuft's shorter side across
        // (small, so a strand a few texels wide stands out of it but a broad light haze on the card does not)...
        private const float GroundPatch = 0.02f;
        // ...and never fewer texels than this.
        private const int LeastGroundPatch = 4;
        // The tuft's strong strands are this share of the way up its texels, ranked by how far each rises above its ground.
        private const float StrongShare = 0.97f;
        // A texel counts as strand from this share of the strong strands' rise, and as all strand from that share.
        private const float StrandFrom = 0.2f, StrandTo = 0.7f;
        // No tuft's strands are taken to be fainter than this (of full white), or a card with none would be cut by its grain.
        private const float FaintestStrand = 0.012f;
        // How far a strand's cover spreads to its neighbours, as a share of the tuft's shorter side, and the fewest texels.
        private const float Spread = 0.025f;
        private const int LeastSpread = 3;
        // The share of each tuft that stays: where its strands lie thickest.
        private const float Kept = 0.45f;
        // A lone strand outside that stays too, a little fainter, so the tips are wisps and not a cut edge.
        private const float StrandShow = 0.9f;
        // A tuft clears over this many texels towards the rim of what its cards show, so no straight edge of a card is left.
        private const int Fade = 6;
        // Cards show the same tuft when the texels both show are at least this share of the texels either shows.
        private const float SameTuft = 0.5f;
        // A card starts a tuft of its own only when less than this share of it lies on tufts already found.
        private const float StrayShare = 0.3f;
        // The cards of one tuft do not all show quite the same box. A tuft is kept inside the box that this share of
        // them show on every side, so their rims are clear; the few that show less end in a straight cut.
        private const float ClearRims = 0.9f;

        private static string Stamp => string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "HoundFur 2: {0} {1} {2} {3} {4} {5} {6} {7} {8} {9} {10} {11} {12} {13} {14}",
            Cutoff, GroundPatch, LeastGroundPatch, StrongShare, StrandFrom, StrandTo, FaintestStrand, Spread, LeastSpread, Kept, StrandShow, Fade, SameTuft, StrayShare, ClearRims);

        /// <summary>One painted tuft of the fur picture and the cards that show it.</summary>
        public readonly struct Tuft
        {
            /// <summary>The texels its commonest card shows.</summary>
            public readonly RectInt Box;
            /// <summary>The part of <see cref="Box"/> that nearly all its cards show: the tuft is kept only inside it.</summary>
            public readonly RectInt Inner;
            /// <summary>How many cards show it.</summary>
            public readonly int Cards;

            public Tuft(RectInt box, RectInt inner, int cards)
            {
                Box = box;
                Inner = inner;
                Cards = cards;
            }
        }

        /// <summary>
        /// The swap that puts the cut fur on a placed wolf, making or refreshing the cut picture and its material
        /// first. Null when the wolf model, its fur or its picture is not there (the fur then draws as it came).
        /// </summary>
        public static MaterialSwap[] Swaps(StringBuilder report = null)
        {
            var wolf = AssetDatabase.LoadAssetAtPath<GameObject>(ModelAssets.WolfPath);
            if (wolf == null || !File.Exists(Picture)) return null;
            Mesh mesh = null;
            Material fur = null;
            foreach (SkinnedMeshRenderer r in wolf.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                foreach (Material m in r.sharedMaterials)
                    if (m != null && m.name == FurMaterial) { mesh = r.sharedMesh; fur = m; }
            if (mesh == null || fur == null || !fur.HasProperty("alphaCutoff") || !fur.HasProperty("baseColorTexture")) return null;

            var importer = AssetImporter.GetAtPath(CutPicture) as TextureImporter;
            if (importer == null || importer.userData != Stamp || !File.Exists(CutPicture))
            {
                var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!source.LoadImage(File.ReadAllBytes(Picture))) { Object.DestroyImmediate(source); return null; }
                int width = source.width, height = source.height;
                Color32[] texels = source.GetPixels32();
                Object.DestroyImmediate(source);

                List<(RectInt box, int count)> cards = Cards(mesh.uv, mesh.triangles, width, height);
                List<Tuft> tufts = Tufts(cards, width, height);
                float[] cover = Cover(texels, width, height, tufts, cards);
                int kept = 0, all = 0, onTufts = 0;
                for (int i = 0; i < texels.Length; i++)
                {
                    texels[i].a = (byte)Mathf.RoundToInt(Mathf.Clamp01(cover[i]) * 255f);
                    if (cover[i] >= Cutoff) kept++;
                }
                foreach ((RectInt _, int count) in cards) all += count;
                foreach (Tuft tuft in tufts) onTufts += tuft.Cards;
                if (report != null)
                {
                    report.AppendLine($"   hound fur: {all} cards on {tufts.Count} tufts ({all - onTufts} show part of a tuft or lie across several); {kept * 100f / texels.Length:0}% of the fur picture is kept, the rest cut away");
                    foreach (Tuft tuft in tufts)
                        report.AppendLine($"      tuft x {tuft.Box.xMin}..{tuft.Box.xMax} y {tuft.Box.yMin}..{tuft.Box.yMax}, kept inside x {tuft.Inner.xMin}..{tuft.Inner.xMax} y {tuft.Inner.yMin}..{tuft.Inner.yMax}: {tuft.Cards} cards");
                }

                var cut = new Texture2D(width, height, TextureFormat.RGBA32, false);
                cut.SetPixels32(texels);
                byte[] png = cut.EncodeToPNG();
                Object.DestroyImmediate(cut);
                Folder("Assets/Gravelight/Textures", "Enemies");
                File.WriteAllBytes(CutPicture, png);
                AssetDatabase.ImportAsset(CutPicture);
                importer = (TextureImporter)AssetImporter.GetAtPath(CutPicture);
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = false;   // the colours under the cut are the card's own: nothing to bleed in
                importer.mipmapEnabled = true;
                importer.mipMapsPreserveCoverage = true;   // or the tufts thin out and vanish as the wolf gets farther off
                importer.alphaTestReferenceValue = Cutoff;
                importer.wrapMode = TextureWrapMode.Repeat;   // some cards lie one picture to the right
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 8;
                importer.userData = Stamp;
                importer.SaveAndReimport();
            }
            var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(CutPicture);
            if (picture == null) return null;

            Folder("Assets/Gravelight/Materials", "Enemies");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(CutMaterial);
            if (mat == null)
            {
                mat = new Material(fur);
                AssetDatabase.CreateAsset(mat, CutMaterial);
            }
            mat.shader = fur.shader;
            mat.CopyPropertiesFromMaterial(fur);
            mat.SetTexture("baseColorTexture", picture);
            mat.SetFloat("_AlphaCutoffEnable", 1f);
            mat.SetFloat("alphaCutoff", Cutoff);
            // The cards' normals all point away from the wolf. The download has them turned about on a card seen from behind, which
            // lit it as if it faced into the body: black specks along the back and the tail. They stay as they are (mode "None").
            mat.SetFloat("_DoubleSidedNormalMode", 2f);
            mat.SetVector("_DoubleSidedConstants", new Vector4(1f, 1f, 1f, 0f));
            ModelMaterials.Validate(mat);
            if (!mat.IsKeywordEnabled("_ALPHATEST_ON")) throw new System.InvalidOperationException($"material '{mat.name}' was set to cut the fur out by its picture and does not");
            EditorUtility.SetDirty(mat);
            return new[] { new MaterialSwap { Named = FurMaterial, With = mat } };
        }

        private static void Folder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }

        /// <summary>
        /// The box of texels each separate piece of a mesh shows, from where its corners lie on a picture
        /// <paramref name="width"/> by <paramref name="height"/> texels (each fur card is one piece), and how many
        /// pieces show that very box; the commonest first. A piece laid on a repeat of the picture is brought back
        /// onto it; a box may still overhang the picture's edge by the little its card does.
        /// </summary>
        public static List<(RectInt box, int count)> Cards(Vector2[] uv, int[] triangles, int width, int height)
        {
            var parent = new int[uv.Length];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            for (int t = 0; t + 2 < triangles.Length; t += 3)
            {
                Join(parent, triangles[t], triangles[t + 1]);
                Join(parent, triangles[t], triangles[t + 2]);
            }
            var pieces = new Dictionary<int, (Vector2 min, Vector2 max)>();
            foreach (int corner in triangles)
            {
                int piece = Root(parent, corner);
                pieces[piece] = pieces.TryGetValue(piece, out (Vector2 min, Vector2 max) box)
                    ? (Vector2.Min(box.min, uv[corner]), Vector2.Max(box.max, uv[corner]))
                    : (uv[corner], uv[corner]);
            }
            var counts = new Dictionary<(int, int, int, int), int>();
            foreach ((Vector2 min, Vector2 max) in pieces.Values)
            {
                var repeat = new Vector2(Mathf.Floor((min.x + max.x) * 0.5f), Mathf.Floor((min.y + max.y) * 0.5f));
                int x0 = Mathf.FloorToInt((min.x - repeat.x) * width), x1 = Mathf.CeilToInt((max.x - repeat.x) * width);
                int y0 = Mathf.FloorToInt((min.y - repeat.y) * height), y1 = Mathf.CeilToInt((max.y - repeat.y) * height);
                if (x1 - x0 < 2 || y1 - y0 < 2) continue;
                counts[(x0, y0, x1, y1)] = counts.TryGetValue((x0, y0, x1, y1), out int n) ? n + 1 : 1;
            }
            var cards = new List<(RectInt box, int count)>();
            foreach (KeyValuePair<(int x0, int y0, int x1, int y1), int> c in counts)
                cards.Add((new RectInt(c.Key.x0, c.Key.y0, c.Key.x1 - c.Key.x0, c.Key.y1 - c.Key.y0), c.Value));
            cards.Sort((a, b) =>
            {
                int order = b.count.CompareTo(a.count);
                if (order == 0) order = Area(b.box).CompareTo(Area(a.box));
                if (order == 0) order = a.box.y.CompareTo(b.box.y);
                if (order == 0) order = a.box.x.CompareTo(b.box.x);
                if (order == 0) order = a.box.width.CompareTo(b.box.width);
                return order;
            });
            return cards;
        }

        private static int Root(int[] parent, int i)
        {
            while (parent[i] != i)
            {
                parent[i] = parent[parent[i]];
                i = parent[i];
            }
            return i;
        }

        private static void Join(int[] parent, int a, int b)
        {
            int ra = Root(parent, a), rb = Root(parent, b);
            if (ra != rb) parent[rb] = ra;
        }

        private static int Area(RectInt r) => r.width * r.height;

        private static RectInt Shared(RectInt a, RectInt b)
        {
            int x0 = Mathf.Max(a.xMin, b.xMin), x1 = Mathf.Min(a.xMax, b.xMax), y0 = Mathf.Max(a.yMin, b.yMin), y1 = Mathf.Min(a.yMax, b.yMax);
            return new RectInt(x0, y0, Mathf.Max(0, x1 - x0), Mathf.Max(0, y1 - y0));
        }

        /// <summary>
        /// The painted tufts that <paramref name="cards"/> (commonest first, as <see cref="Cards"/> gives them) show.
        /// Cards whose boxes are much alike show one tuft: its box is the commonest of theirs, and its inner box
        /// what nearly all of them show. A card that shows only part of a tuft, or lies across several, starts none.
        /// </summary>
        public static List<Tuft> Tufts(List<(RectInt box, int count)> cards, int width, int height)
        {
            var picture = new RectInt(0, 0, width, height);
            var boxes = new List<RectInt>();
            var members = new List<List<(RectInt box, int count)>>();
            foreach ((RectInt box, int count) in cards)
            {
                RectInt on = Shared(box, picture);
                if (on.width < 2 || on.height < 2) continue;
                int best = -1, claimed = 0;
                float bestAlike = 0f;
                for (int i = 0; i < boxes.Count; i++)
                {
                    int both = Area(Shared(on, boxes[i]));
                    claimed += both;
                    float alike = both / (float)(Area(on) + Area(boxes[i]) - both);
                    if (alike <= bestAlike) continue;
                    bestAlike = alike;
                    best = i;
                }
                if (best >= 0 && bestAlike >= SameTuft) members[best].Add((on, count));
                else if (claimed < StrayShare * Area(on))
                {
                    boxes.Add(on);
                    members.Add(new List<(RectInt box, int count)> { (on, count) });
                }
            }
            var tufts = new List<Tuft>();
            for (int i = 0; i < boxes.Count; i++)
            {
                var lefts = new List<(int value, int count)>();
                var rights = new List<(int value, int count)>();
                var bottoms = new List<(int value, int count)>();
                var tops = new List<(int value, int count)>();
                int all = 0;
                foreach ((RectInt box, int count) in members[i])
                {
                    lefts.Add((box.xMin, count));
                    rights.Add((-box.xMax, count));
                    bottoms.Add((box.yMin, count));
                    tops.Add((-box.yMax, count));
                    all += count;
                }
                // On each side, the line that ClearRims of the cards reach or pass.
                int left = Reached(lefts, all), right = -Reached(rights, all), bottom = Reached(bottoms, all), top = -Reached(tops, all);
                var inner = Shared(new RectInt(left, bottom, Mathf.Max(0, right - left), Mathf.Max(0, top - bottom)), boxes[i]);
                tufts.Add(new Tuft(boxes[i], inner, all));
            }
            return tufts;
        }

        // The smallest of the values that ClearRims of the cards are at or below.
        private static int Reached(List<(int value, int count)> values, int all)
        {
            values.Sort((a, b) => a.value.CompareTo(b.value));
            int sum = 0;
            foreach ((int value, int count) in values)
            {
                sum += count;
                if (sum >= ClearRims * all) return value;
            }
            return values[values.Count - 1].value;
        }

        /// <summary>
        /// How much of each texel of <paramref name="picture"/> stays, 0 to 1 (it is drawn from <see cref="Cutoff"/>
        /// up): in each of <paramref name="tufts"/>, the part where its light strands lie thickest and the lone
        /// strands beyond it, clearing towards the rim of its inner box. Nothing outside the tufts' inner boxes, nor
        /// where one of <paramref name="cards"/> overhangs the picture's edge and would show the far side's texels.
        /// </summary>
        public static float[] Cover(Color32[] picture, int width, int height, List<Tuft> tufts, List<(RectInt box, int count)> cards)
        {
            var cover = new float[width * height];
            var claimed = new bool[width * height];
            foreach (Tuft tuft in tufts)
            {
                RectInt box = tuft.Box, inner = tuft.Inner;
                int w = box.width, h = box.height, shorter = Mathf.Min(w, h);
                if (inner.width < 1 || inner.height < 1) continue;
                var light = new float[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Color32 c = picture[(box.y + y) * width + box.x + x];
                        light[y * w + x] = (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f;
                    }
                float[] ground = Blurred(light, w, h, Mathf.Max(LeastGroundPatch, Mathf.RoundToInt(GroundPatch * shorter)));
                var rise = new float[w * h];
                for (int i = 0; i < rise.Length; i++) rise[i] = Mathf.Max(0f, light[i] - ground[i]);
                float strong = Mathf.Max(AtShare(rise, StrongShare), FaintestStrand);
                var strand = new float[w * h];
                for (int i = 0; i < strand.Length; i++)
                    strand[i] = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(StrandFrom * strong, StrandTo * strong, rise[i]));
                float[] thick = Blurred(strand, w, h, Mathf.Max(LeastSpread, Mathf.RoundToInt(Spread * shorter)));
                var within = new float[inner.width * inner.height];
                for (int y = 0; y < inner.height; y++)
                    for (int x = 0; x < inner.width; x++)
                        within[y * inner.width + x] = thick[(inner.y - box.y + y) * w + inner.x - box.x + x];
                float level = Mathf.Max(AtShare(within, 1f - Kept), 1e-4f);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int px = box.x + x, py = box.y + y, i = y * w + x, at = py * width + px;
                        int rim = Mathf.Min(Mathf.Min(px - inner.xMin, inner.xMax - 1 - px), Mathf.Min(py - inner.yMin, inner.yMax - 1 - py));
                        float keep = rim < 0 ? 0f
                            : Mathf.Max(Mathf.Clamp01(Cutoff * thick[i] / level), strand[i] * StrandShow) * Mathf.SmoothStep(0f, 1f, (rim + 0.5f) / Fade);
                        cover[at] = claimed[at] ? Mathf.Min(cover[at], keep) : keep;
                        claimed[at] = true;
                    }
            }
            // Past the picture's edge a card shows the far side's texels: those are cleared, whatever tuft lies there.
            foreach ((RectInt card, int _) in cards)
            {
                if (card.xMin >= 0 && card.yMin >= 0 && card.xMax <= width && card.yMax <= height) continue;
                for (int y = card.yMin; y < card.yMax; y++)
                    for (int x = card.xMin; x < card.xMax; x++)
                        if (x < 0 || x >= width || y < 0 || y >= height)
                            cover[Wrapped(y, height) * width + Wrapped(x, width)] = 0f;
            }
            return cover;
        }

        private static int Wrapped(int i, int size) => ((i % size) + size) % size;

        /// <summary>The value a <paramref name="share"/> of the way up <paramref name="values"/> when they are ranked.</summary>
        private static float AtShare(float[] values, float share)
        {
            var ranked = (float[])values.Clone();
            System.Array.Sort(ranked);
            return ranked[Mathf.Clamp(Mathf.RoundToInt(share * (ranked.Length - 1)), 0, ranked.Length - 1)];
        }

        // Three runs of a box average each way: near enough a soft round blur about "radius" texels wide.
        private static float[] Blurred(float[] values, int w, int h, int radius)
        {
            var a = (float[])values.Clone();
            var b = new float[a.Length];
            float span = 2 * radius + 1;
            for (int pass = 0; pass < 3; pass++)
            {
                for (int y = 0; y < h; y++)
                {
                    int row = y * w;
                    float sum = 0f;
                    for (int k = -radius; k <= radius; k++) sum += a[row + Mathf.Clamp(k, 0, w - 1)];
                    for (int x = 0; x < w; x++)
                    {
                        b[row + x] = sum / span;
                        sum += a[row + Mathf.Min(x + radius + 1, w - 1)] - a[row + Mathf.Max(x - radius, 0)];
                    }
                }
                for (int x = 0; x < w; x++)
                {
                    float sum = 0f;
                    for (int k = -radius; k <= radius; k++) sum += b[Mathf.Clamp(k, 0, h - 1) * w + x];
                    for (int y = 0; y < h; y++)
                    {
                        a[y * w + x] = sum / span;
                        sum += b[Mathf.Min(y + radius + 1, h - 1) * w + x] - b[Mathf.Max(y - radius, 0) * w + x];
                    }
                }
            }
            return a;
        }
    }
}
