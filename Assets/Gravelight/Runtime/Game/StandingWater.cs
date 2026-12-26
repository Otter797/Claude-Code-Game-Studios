using Gravelight.Config;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.Game
{
    /// <summary>
    /// Water that stands on a map's floors: each puddle is laid on the stones as a decal that darkens them and makes them smooth
    /// and level, so that torches shine in it. It takes no room and nobody wades in it.
    /// </summary>
    public static class StandingWater
    {
        /// <summary>How many shapes there are side by side, and one over the other, on the water's picture.</summary>
        public const int Across = 2;
        /// <summary>How far above and below the floor a puddle reaches, metres: enough for uneven stones, and not over anybody's feet.</summary>
        public const float Reach = 0.045f;

        /// <summary>Lays the puddles under a "Water" object on <paramref name="root"/>. Returns it; null when there are none, or nothing to draw them with.</summary>
        /// <param name="seen">From how far they are drawn, metres.</param>
        public static Transform Build(Transform root, PuddleSpot[] spots, Material water, float seen)
        {
            if (spots == null || spots.Length == 0 || water == null) return null;
            var parent = new GameObject("Water").transform;
            parent.SetParent(root, false);
            for (int i = 0; i < spots.Length; i++)
            {
                PuddleSpot spot = spots[i];
                var puddle = new GameObject("Puddle_" + i);
                puddle.transform.SetParent(parent, false);
                puddle.transform.SetLocalPositionAndRotation(spot.Position, Quaternion.Euler(90f, spot.Yaw, 0f));   // it is thrown straight down
                var decal = puddle.AddComponent<DecalProjector>();
                decal.material = water;
                decal.size = new Vector3(spot.Size, spot.Size, 2f * Reach);
                decal.pivot = Vector3.zero;
                decal.uvScale = Vector2.one / Across;
                decal.uvBias = ShapeAt(spot.Shape);
                decal.drawDistance = seen;
                decal.fadeScale = 0.85f;
            }
            return parent;
        }

        /// <summary>Where on the water's picture a shape begins, 0..1 across and up.</summary>
        public static Vector2 ShapeAt(int shape)
        {
            int own = ((shape % (Across * Across)) + Across * Across) % (Across * Across);
            return new Vector2(own % Across, own / Across) / Across;
        }
    }
}
