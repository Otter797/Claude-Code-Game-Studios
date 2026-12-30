using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>The photographs that the lock on the screen is made of (see LockpickView). Without one its place stays dark.</summary>
    [System.Serializable]
    public struct LockpickPictures
    {
        [Tooltip("The lock's plate on its boards, without what turns in it.")]
        public Sprite Front;
        [Tooltip("The brass rose that turns in the plate, and by itself what is cut into it: its flower and the keyhole.")]
        public Sprite Rose, Cuts;
        [Tooltip("The wrench as it hangs from the keyhole, and its shadow.")]
        public Sprite Wrench, WrenchShadow;
        [Tooltip("The pick as it stands in the keyhole, and its shadow.")]
        public Sprite Pick, PickShadow;
    }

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

        [Header("Lock tiers (Novice to Master)")]
        [Tooltip("Per tier, in order Novice, Apprentice, Adept, Expert, Master: sweet spot half-width (degrees), "
                 + "pick durability (seconds of straining), chest gold multiplier, and how often chests roll it.")]
        public LockTierTuning[] Tiers =
        {
            new LockTierTuning { SweetSpotHalfWidth = 16f, PickDurability = 1.4f, GoldMultiplier = 1.0f, Weight = 25f },
            new LockTierTuning { SweetSpotHalfWidth = 11f, PickDurability = 1.1f, GoldMultiplier = 1.25f, Weight = 30f },
            new LockTierTuning { SweetSpotHalfWidth = 7f, PickDurability = 0.9f, GoldMultiplier = 1.6f, Weight = 25f },
            new LockTierTuning { SweetSpotHalfWidth = 4.5f, PickDurability = 0.7f, GoldMultiplier = 2.1f, Weight = 15f },
            new LockTierTuning { SweetSpotHalfWidth = 2.5f, PickDurability = 0.5f, GoldMultiplier = 3.0f, Weight = 5f },
        };

        [Header("Controls and feedback")]
        [Tooltip("Pick degrees per pixel of mouse movement.")]
        [Min(0.001f)] public float MouseDegreesPerPixel = 0.25f;
        [Tooltip("Pick degrees per second at full gamepad stick.")]
        [Min(1f)] public float StickDegreesPerSecond = 120f;
        [Tooltip("Pixels the pick shakes in the lock while it strains.")]
        [Min(0f)] public float StrainShakePixels = 6f;

        [Header("How it looks")]
        [Tooltip("The photographs that the lock on the screen is made of. The map builder fills them in.")]
        public LockpickPictures Pictures;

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

        /// <summary>The tuning for <paramref name="tier"/> (falls back to the base values when missing).</summary>
        public LockTierTuning Tuning(LockTier tier) =>
            Tiers != null && (int)tier < Tiers.Length ? Tiers[(int)tier]
                : new LockTierTuning { SweetSpotHalfWidth = SweetSpotHalfWidth, PickDurability = PickDurability, GoldMultiplier = 1f, Weight = 1f };

        /// <summary>The settings for a lock of <paramref name="tier"/>.</summary>
        public LockpickSettings ToSettings(LockTier tier) => LockTiers.Apply(ToSettings(), Tuning(tier));

        /// <summary>A random sweet-spot angle inside the edge margin.</summary>
        public float RandomSweetSpot()
        {
            float margin = Mathf.Min(SweetSpotEdgeMargin, MaxAngle * 0.5f);
            return Random.Range(margin, MaxAngle - margin);
        }
    }
}
