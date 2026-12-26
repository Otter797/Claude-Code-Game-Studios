using Gravelight.EditorTools;
using Gravelight.Game;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The fireball and its burst show flames, and are not white cut-outs (effects tour, 2026-12-25).</summary>
    public sealed class FireballPictureTests
    {
        // As bright as this in its weakest colour a spot is as good as white on the screen. Dimmer than this in its strongest it is not seen.
        private const float White = 0.5f, Seen = 0.1f;
        private const int EveryNth = 5;

        [TestCase(false, 0.1f)]
        [TestCase(true, 0.15f)]   // its first frames are a white-hot flash
        public void ItsFlames_AreNotBurntToWhite(bool burst, float most)
        {
            FxLibrary fx = FxLibrary.Instance;
            Assume.That(fx, Is.Not.Null, "the effects library is written by the map builder");
            Material shown = burst ? fx.Explosion : fx.Fireball;
            var picture = (Texture2D)shown.GetTexture("_UnlitColorMap");
            // An unlit picture is drawn in its colour, and once more in the colour of its glow.
            Color whole = shown.GetColor("_UnlitColor").linear + shown.GetColor("_EmissiveColor");
            Color32[] texels = ModelMaterials.Texels(picture);
            int drawn = 0, white = 0, last = burst ? 2 * fx.ExplosionColumns : int.MaxValue;
            for (int i = 0; i < texels.Length; i += EveryNth)
            {
                if (texels[i].a < 100 || Frame(i, picture, burst ? fx.ExplosionColumns : fx.FireballColumns, burst ? fx.ExplosionRows : fx.FireballRows) >= last) continue;
                Color light = ((Color)texels[i]).linear * whole;
                if (light.maxColorComponent < Seen) continue;
                drawn++;
                if (Mathf.Min(light.r, light.g, light.b) >= White) white++;
            }
            Assert.Greater(drawn, 1000, "there is something to see");
            Assert.Less(white / (float)drawn, most, "the share of it that is white");
        }

        // The frame that a texel belongs to; the first is at the top left.
        private static int Frame(int texel, Texture2D sheet, int columns, int rows)
        {
            int x = texel % sheet.width, y = texel / sheet.width;
            return (rows - 1 - y * rows / sheet.height) * columns + x * columns / sheet.width;
        }
    }
}
