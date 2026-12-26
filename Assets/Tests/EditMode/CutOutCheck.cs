using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// Shared by the tests of models made of cards (fur, hair, beards): whether a material really cuts its cards
    /// out by its picture, or would draw each card whole.
    /// </summary>
    internal static class CutOutCheck
    {
        /// <summary>
        /// What is wrong with <paramref name="material"/> that would make it draw its cards whole, or null when it
        /// cuts them out at <paramref name="leastCutoff"/> or more (a cut-out draws a texel only where the picture's
        /// cover is at least its cutoff: 0 draws every texel).
        /// </summary>
        public static string DrawsWholeCards(Material material, float leastCutoff)
        {
            if (material == null) return "no material";
            if (!material.HasProperty("alphaCutoff") || !material.HasProperty("baseColorTexture")) return $"material '{material.name}' is not of the kind that cuts out (shader {material.shader.name})";
            if (material.GetFloat("alphaCutoff") < leastCutoff) return $"material '{material.name}' cuts nothing out (cutoff {material.GetFloat("alphaCutoff"):0.##})";
            if (!material.IsKeywordEnabled("_ALPHATEST_ON")) return $"material '{material.name}' has a cutoff but its cut-out is switched off";
            Texture picture = material.GetTexture("baseColorTexture");
            if (picture == null) return $"material '{material.name}' has no picture";
            if (!GraphicsFormatUtility.HasAlphaChannel(picture.graphicsFormat)) return $"picture '{picture.name}' of material '{material.name}' has no cover to cut by ({picture.graphicsFormat})";
            return null;
        }
    }
}
