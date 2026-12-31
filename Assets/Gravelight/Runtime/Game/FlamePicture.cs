using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// A flame on a torch, a candle or in a lantern. A map is built with a plain glowing drop where each flame burns;
    /// when the map loads this puts the effect library's moving picture of a flame in the drop's place, standing on
    /// its lowest point and facing the eye. With no such picture in the library the drop stays.
    /// </summary>
    [DefaultExecutionOrder(-50)]   // before DistanceCull lists what it hides, so a candle's flame goes with the candle
    public sealed class FlamePicture : MonoBehaviour
    {
        /// <summary>How it burns: small and still, tall and ragged, or broad, with several tongues.</summary>
        public enum Kind { Candle, Torch, Hearth }

        /// <summary>How far up a frame of the picture a flame's foot is, and how far up its tip reaches at most, 0..1.</summary>
        public const float Foot = 0.05f, Tip = 0.97f;

        [SerializeField] private Kind _kind;
        [SerializeField] private float _height = 0.07f;

        /// <summary>Sets how it burns and how tall it is, metres. The object stands at the flame's middle.</summary>
        public void Configure(Kind kind, float height)
        {
            _kind = kind;
            _height = height;
        }

        private void Awake() => Kindle();

        /// <summary>Puts the picture in the drop's place. Returns it, or null when the library has none and the drop stays.</summary>
        public Flipbook Kindle()
        {
            Flipbook flame = Light(transform.parent, transform.localPosition + Vector3.down * (_height * 0.5f), _kind, _height);
            if (flame == null) return null;
            if (TryGetComponent(out MeshRenderer drop))
            {
                drop.enabled = false;
                if (Application.isPlaying) Destroy(drop);   // gone for good: DistanceCull would switch it on again
                else DestroyImmediate(drop);
            }
            return flame;
        }

        /// <summary>Lights a flame that stands on <paramref name="foot"/>, in the space of <paramref name="holder"/>. Null when the library has no picture of one.</summary>
        /// <param name="height">How tall it is, metres. The picture's own size is <see cref="SizeOf"/> that.</param>
        public static Flipbook Light(Transform holder, Vector3 foot, Kind kind, float height)
        {
            FxLibrary fx = FxLibrary.Instance;
            Material picture = fx == null ? null : kind == Kind.Hearth ? fx.HearthFlame : kind == Kind.Torch ? fx.TorchFlame : fx.CandleFlame;
            if (picture == null || height <= 0f) return null;

            // Two flames side by side must not move as one: each starts on a frame that follows from where it stands.
            Vector3 at = holder != null ? holder.TransformPoint(foot) : foot;
            float start = Mathf.Repeat(at.x * 12.9898f + at.y * 37.719f + at.z * 78.233f, 1f) * fx.FlameColumns * fx.FlameRows;
            Flipbook flame = Flipbook.Make(holder, picture, fx.FlameColumns, fx.FlameRows, SizeOf(height),
                kind == Kind.Hearth ? fx.HearthFlameFramesPerSecond : kind == Kind.Torch ? fx.TorchFlameFramesPerSecond : fx.CandleFlameFramesPerSecond, loop: true, startFrame: start, foot: Foot);
            flame.name = "FlamePicture";
            flame.transform.localPosition = foot;
            return flame;
        }

        /// <summary>How large the picture of a flame is that is so tall, metres.</summary>
        public static float SizeOf(float height) => height / (Tip - Foot);
    }
}
