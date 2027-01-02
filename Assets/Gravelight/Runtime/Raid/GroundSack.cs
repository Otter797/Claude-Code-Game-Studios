using Gravelight.Config;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Raid
{
    /// <summary>
    /// A small sack on the floor with what the player has put down. What is in it is kept by <see cref="RaidSession"/>; here is only where
    /// it lies and how it looks.
    /// </summary>
    public sealed class GroundSack : MonoBehaviour
    {
        // How far from a wall its middle stays, and the nearest to the player it is put, metres.
        private const float FromWalls = 0.25f, Nearest = 0.35f;

        /// <summary>Where the player looks to look into it.</summary>
        public Vector3 InteractPoint => transform.position + Vector3.up * 0.15f;

        /// <summary>Puts a new sack on the floor before the player, this side of any wall.</summary>
        public static GroundSack PutDown(RaidConfig config, FighterController player)
        {
            Transform body = player.transform, eyes = player.Eyes != null ? player.Eyes : body;
            Vector3 ahead = eyes.forward;
            ahead.y = 0f;
            ahead = ahead.sqrMagnitude > 0.01f ? ahead.normalized : body.forward;
            float far = config.SackAhead;
            if (Meets(eyes.position, ahead, far + FromWalls, out RaycastHit wall)) far = Mathf.Max(Nearest, wall.distance - FromWalls);
            Vector3 over = eyes.position + ahead * far;
            var go = new GameObject("Sack");
            go.transform.position = Meets(over, Vector3.down, 4f, out RaycastHit floor) ? floor.point : new Vector3(over.x, body.position.y, over.z);
            go.transform.rotation = Quaternion.LookRotation(-ahead);
            if (config.SackModel != null) ModelFit.Place(config.SackModel, go.transform, ModelFit.Measure.Height, config.SackHeight, 0f);
            else
            {
                GameObject heap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                heap.transform.SetParent(go.transform, false);
                heap.transform.localPosition = Vector3.up * config.SackHeight * 0.5f;
                heap.transform.localScale = Vector3.one * config.SackHeight;
            }
            foreach (Collider c in go.GetComponentsInChildren<Collider>()) Destroy(c);     // nobody stumbles over it
            return go.AddComponent<GroundSack>();
        }

        // The first thing in the way that stays where it is: no person and no beast.
        private static bool Meets(Vector3 from, Vector3 way, float far, out RaycastHit nearest)
        {
            nearest = default;
            bool any = false;
            foreach (RaycastHit hit in Physics.RaycastAll(from, way, far, ~0, QueryTriggerInteraction.Ignore))
            {
                if (any && hit.distance >= nearest.distance) continue;
                if (hit.collider.GetComponentInParent<BanditAI>() != null || hit.collider.GetComponentInParent<FighterController>() != null) continue;
                (nearest, any) = (hit, true);
            }
            return any;
        }
    }
}
