using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Carries the bandit's shirt on under his arms. His maker closed the armholes of the vest with a lid each and painted it
    /// black, not to be seen; with an arm raised it is, and looked like a hole into an empty vest. This paints the weave of the
    /// sleeves over the two lids in a copy of the vest's picture, and gives a material that shows it; the downloaded file is
    /// untouched. The copy lies with his prefab, in the folder that is not shared.
    /// </summary>
    public static class BanditShirt
    {
        /// <summary>The material of the vest and its sleeves.</summary>
        public const string MaterialName = "material";
        private const string Picture = "diffuseTexture";
        // Raised whenever the recipe below changes, so the picture is painted again.
        private const string Stamp = "shirt-v3";

        // The places of the lids in the vest's picture, and where there is nothing but the weave of a sleeve (0 to 1, from the bottom left).
        // A lid has a light rim, but one with gaps, and what is round it is as dark: the paint is not to go further than this.
        private static readonly Rect[] Lids = { Rect.MinMaxRect(0.345f, 0.471f, 0.42f, 0.551f), Rect.MinMaxRect(0.606f, 0.464f, 0.682f, 0.541f) };
        private static readonly Rect Weave = new Rect(0.045f, 0.62f, 0.115f, 0.135f);
        // A lid is what is no brighter than this, on the average of a texel and those round it, and it is no smaller than this share of the picture.
        private const int Black = 40;
        private const float Smallest = 0.002f;
        // How far into the corners of its place a lid goes (2 = all the way; a lid is an egg, lying aslant).
        private const float Corner = 1.5f;
        // How bright the weave is at the rim of a lid, where the vest shades it, and further in, and how far in that is, as a share of the picture's width.
        private const float AtRim = 0.45f, Within = 0.85f, Shaded = 0.012f;

        /// <summary>The vest's material with a shirt under the arms, painted when missing or out of date. <paramref name="from"/> itself when it is not the material this knows.</summary>
        public static Material Shirt(Material from, string path, string picturePath)
        {
            var colour = from.HasProperty(Picture) ? from.GetTexture(Picture) as Texture2D : null;
            if (colour == null) return from;
            if (!ModelMaterials.IsMade(picturePath, Stamp))
            {
                Color32[] texels = ModelMaterials.Texels(colour);
                if (!Paint(texels, colour.width, colour.height))
                {
                    Debug.LogError("[Gravelight] The bandit's vest has no black lids in its armholes to paint over (has the model changed?); it is left as it was.");
                    return from;
                }
                ModelMaterials.SavePicture(picturePath, texels, colour.width, colour.height, true, false, colour.wrapMode, Stamp, fine: true);
            }
            Material shirt = ModelMaterials.Copy(from, path);
            shirt.SetTexture(Picture, AssetDatabase.LoadAssetAtPath<Texture2D>(picturePath));
            EditorUtility.SetDirty(shirt);
            return shirt;
        }

        /// <summary>Paints the weave over both lids (texels from the bottom left). False, with nothing painted, when one is not where it should be.</summary>
        public static bool Paint(Color32[] texels, int width, int height)
        {
            var painted = new List<(int at, Color32 with)>();
            foreach (Rect lid in Lids)
            {
                Dictionary<int, int> inside = Lid(texels, width, new RectInt((int)(lid.x * width), (int)(lid.y * height), (int)(lid.width * width), (int)(lid.height * height)));
                if (inside.Count < Smallest * width * height) return false;
                int left = (int)(Weave.x * width), low = (int)(Weave.y * height), wide = (int)(Weave.width * width), high = (int)(Weave.height * height);
                foreach (KeyValuePair<int, int> t in inside)
                {
                    // There and back over the piece of weave, so that it meets itself without a seam.
                    int x = left + (int)Mathf.PingPong(t.Key % width, wide - 1), y = low + (int)Mathf.PingPong(t.Key / width, high - 1);
                    Color c = texels[y * width + x];
                    c *= Mathf.Lerp(AtRim, Within, t.Value / (Shaded * width));
                    c.a = 1f;
                    painted.Add((t.Key, c));
                }
            }
            foreach ((int at, Color32 with) in painted) texels[at] = with;
            return true;
        }

        // The black texels in the middle of a place that hang together, those in its corners left out, and how many texels in from the rim each lies.
        private static Dictionary<int, int> Lid(Color32[] texels, int width, RectInt place)
        {
            bool Dark(int x, int y)
            {
                Vector2 off = (new Vector2(x + 0.5f, y + 0.5f) - place.center) / place.size * 2f;
                if (Mathf.Abs(off.x) > 1f || Mathf.Abs(off.y) > 1f || Mathf.Abs(off.x) + Mathf.Abs(off.y) > Corner) return false;
                int sum = 0;
                for (int v = y - 1; v <= y + 1; v++)
                    for (int u = x - 1; u <= x + 1; u++)
                    {
                        Color32 c = texels[v * width + u];
                        sum += Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                    }
                return sum <= Black * 9;
            }
            var found = new HashSet<int>();
            var next = new Queue<int>();
            int from = (int)place.center.y * width + (int)place.center.x;
            if (Dark(from % width, from / width))
            {
                found.Add(from);
                next.Enqueue(from);
            }
            var rim = new Queue<int>();
            var into = new Dictionary<int, int>();
            while (next.Count > 0)
            {
                int t = next.Dequeue(), x = t % width, y = t / width;
                bool edge = false;
                foreach ((int dx, int dy) in Beside)
                {
                    int u = x + dx, v = y + dy;
                    if (!Dark(u, v)) edge = true;
                    else if (found.Add(v * width + u)) next.Enqueue(v * width + u);
                }
                if (!edge) continue;
                into[t] = 0;
                rim.Enqueue(t);
            }
            while (rim.Count > 0)
            {
                int t = rim.Dequeue(), x = t % width, y = t / width;
                foreach ((int dx, int dy) in Beside)
                {
                    int beside = (y + dy) * width + x + dx;
                    if (!found.Contains(beside) || into.ContainsKey(beside)) continue;
                    into[beside] = into[t] + 1;
                    rim.Enqueue(beside);
                }
            }
            return into;
        }

        private static readonly (int, int)[] Beside = { (1, 0), (-1, 0), (0, 1), (0, -1) };
    }
}
