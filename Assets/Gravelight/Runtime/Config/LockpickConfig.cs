using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>
    /// Tuning for the lockpicking minigame (brief Reference B: "find the sweet spot by feel").
    /// Mouse moves the pick, holding LMB turns the cylinder; forcing a stuck cylinder wears the pick.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Lockpick Config", fileName = "LockpickConfig")]
    public sealed class LockpickConfig : ScriptableObject
    {
        [Header("Lock")]
        [Tooltip("The pick sweeps across this many degrees.")]
        [Min(10f)] public float MaxAngle = 180f;
        [Tooltip("Degrees either side of the sweet spot that open the lock. Smaller = harder.")]
        [Min(0.5f)] public float SweetSpotHalfWidth = 6f;
        [Tooltip("Degrees past the sweet spot over which the cylinder's give fades to nothing. Larger = more feedback.")]
        [Min(0f)] public float FalloffRange = 45f;
        [Tooltip("How far (0-1) the cylinder turns just outside the sweet spot.")]
        [Range(0f, 0.99f)] public float MaxPartialTurn = 0.85f;
        [Tooltip("The sweet spot is never placed closer than this to either end of the sweep.")]
        [Min(0f)] public float SweetSpotEdgeMargin = 15f;

        [Header("Cylinder")]
        [Tooltip("Turn per second while tension is held (1 = a full turn).")]
        [Min(0.05f)] public float TurnSpeed = 0.9f;
        [Tooltip("Spring-back per second when tension is released.")]
        [Min(0.05f)] public float ReturnSpeed = 2.5f;

        [Header("Pick")]
        [Tooltip("Seconds a pick survives being forced against a stuck cylinder.")]
        [Min(0.05f)] public float PickDurability = 0.9f;

        [Header("Controls and feedback")]
        [Tooltip("Pick degrees per pixel of mouse movement.")]
        [Min(0.001f)] public float MouseDegreesPerPixel = 0.25f;
        [Tooltip("Pick degrees per second at full gamepad stick.")]
        [Min(1f)] public float StickDegreesPerSecond = 120f;
        [Tooltip("Pixels the lock panel shakes while the pick strains.")]
        [Min(0f)] public float StrainShakePixels = 6f;

        /// <summary>Copies the values the pure model needs.</summary>
        public LockpickSettings ToSettings() => new LockpickSettings
        {
            MaxAngle = MaxAngle,
            SweetSpotHalfWidth = SweetSpotHalfWidth,
            FalloffRange = FalloffRange,
            MaxPartialTurn = MaxPartialTurn,
            TurnSpeed = TurnSpeed,
            ReturnSpeed = ReturnSpeed,
            PickDurability = PickDurability,
        };

        /// <summary>A random sweet-spot angle inside the edge margin.</summary>
        public float RandomSweetSpot()
        {
            float margin = Mathf.Min(SweetSpotEdgeMargin, MaxAngle * 0.5f);
            return Random.Range(margin, MaxAngle - margin);
        }
    }
}
