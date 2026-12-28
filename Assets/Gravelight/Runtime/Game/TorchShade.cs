using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Gravelight.Game
{
    /// <summary>
    /// Holds a torch's light back from what is right beside it. The light stands an arm's length or two from the wall that the
    /// torch hangs on and from the ceiling over it, and gave both many times what the rest of the room gets: their stones were
    /// burnt white. So it shines through a picture that lies all round it (a "cookie") and is darker on those two sides, just as
    /// much as it takes to keep them under a limit. On every other side it is clear, and the room gets what it always got.
    /// <example><code>
    /// TorchShade.Put(light, TorchShade.Picture(640f, 0.5f, 1.3f, 1.4f, 75f));
    /// </code></example>
    /// </summary>
    public static class TorchShade
    {
        // How wide each of the picture's six sides is, texels. It has no detail, and the renderer keeps it at twice this width.
        private const int Size = 64;
        // How firmly the limit is kept. The firmer, the less is taken from what is under it anyway, but the flatter a wall looks
        // (2, 3 and 4 compared in 13 views, 2026-12-27).
        private const float Firmness = 3f;

        /// <summary>How much of a torch's light goes one way, 0..1.</summary>
        /// <param name="way">Which way, of any length: its z is towards the wall that the torch hangs on, its y is up.</param>
        /// <param name="candela">How strong the light is.</param>
        /// <param name="radius">How wide it is (its radius), metres.</param>
        /// <param name="wall">How far that wall is from the light, metres.</param>
        /// <param name="ceiling">How far the ceiling is from it, metres.</param>
        /// <param name="most">The most light that either is to get, lux. It is neared gently, so that no edge shows.</param>
        public static float Share(Vector3 way, float candela, float radius, float wall, float ceiling, float most)
        {
            way.Normalize();
            float back = Over(way.z, wall), up = Over(way.y, ceiling);
            return Mathf.Pow(1f + Mathf.Pow(back, Firmness) + Mathf.Pow(up, Firmness), -1f / Firmness);

            // What a flat surface "far" metres off would get from the bare light, as a multiple of the limit; "facing" is how squarely it is hit.
            float Over(float facing, float far) =>
                facing <= 0f ? 0f : candela * facing / (far * far / (facing * facing) + radius * radius) / most;
        }

        /// <summary>The picture for lights of this strength that hang so far from their wall and ceiling (see <see cref="Share"/>). One does for all of them.</summary>
        public static Cubemap Picture(float candela, float radius, float wall, float ceiling, float most)
        {
            var picture = new Cubemap(Size, GraphicsFormat.R16G16B16A16_SFloat, TextureCreationFlags.None) { name = "TorchShade" };
            var texels = new Color[Size * Size];
            for (int side = 0; side < 6; side++)
            {
                Vector3 ahead = CoreUtils.lookAtList[side], up = CoreUtils.upVectorList[side], right = Vector3.Cross(up, ahead);
                for (int i = 0; i < texels.Length; i++)
                {
                    float across = (i % Size + 0.5f) / Size * 2f - 1f, down = (i / Size + 0.5f) / Size * 2f - 1f;
                    float share = Share(ahead + right * across - up * down, candela, radius, wall, ceiling, most);
                    texels[i] = new Color(share, share, share);
                }
                picture.SetPixels(texels, (CubemapFace)side);
            }
            picture.Apply(false);
            return picture;
        }

        /// <summary>Has a torch's <paramref name="light"/> shine through <paramref name="picture"/>. The light is turned to face its wall.</summary>
        public static void Put(Light light, Cubemap picture)
        {
            light.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            light.cookie = picture;
        }
    }
}
