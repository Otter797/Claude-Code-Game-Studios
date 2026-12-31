using Gravelight.Enemies;
using Gravelight.Game;
using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>
    /// A puff of smoke that spreads, drifts off and thins until it is gone. Main thread only.
    /// <example><code>SmokePuff.Blow(pot, Vector3.up * 0.3f, wide: 0.9f, seconds: 2.5f, cover: 0.6f);</code></example>
    /// </summary>
    internal sealed class SmokePuff : MonoBehaviour
    {
        /// <summary>Brighter than white: the game's picture of smoke is a dark one, and this makes a light grey of it, a little warm as all is by candlelight.</summary>
        internal static readonly Color Grey = new Color(1.5f, 1.31f, 1.1f);
        // It begins at this share of its width, and is as thick as it gets after this share of its time.
        private const float Begins = 0.3f, Thickest = 0.07f;

        private Flipbook _picture;
        private Vector3 _drift;
        private float _seconds, _cover, _age;
        private Color _tint;

        /// <summary>Lets off a puff.</summary>
        /// <param name="drift">Which way and how fast it goes at first, metres a second.</param>
        /// <param name="wide">How wide it gets, metres.</param>
        /// <param name="cover">How much of what is behind it it hides at most, 0..1.</param>
        /// <param name="tint">Its colour, when it is not <see cref="Grey"/>.</param>
        internal static void Blow(Vector3 at, Vector3 drift, float wide, float seconds, float cover, Color? tint = null)
        {
            FxLibrary fx = FxLibrary.Instance;
            if (fx == null || fx.Smoke == null) return;
            var puff = new GameObject("SmokePuff").AddComponent<SmokePuff>();
            puff.transform.position = at;
            (puff._drift, puff._seconds, puff._cover, puff._tint) = (drift, Mathf.Max(0.05f, seconds), cover, tint ?? Grey);
            puff._picture = Flipbook.Make(puff.transform, fx.Smoke, fx.SmokeColumns, fx.SmokeRows, wide, fx.SmokeFramesPerSecond, true,
                Random.Range(0, fx.SmokeColumns * fx.SmokeRows), Random.Range(0f, 360f));
            puff._picture.Fill(wide * 0.5f, BloodFx.FloorUnder(at));
            puff.Show();
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _seconds)
            {
                Destroy(gameObject);
                return;
            }
            transform.position += _drift * (Time.deltaTime * (1f - _age / _seconds));
            Show();
        }

        private void Show()
        {
            float share = _age / _seconds, left = 1f - share;
            transform.localScale = Vector3.one * Mathf.Lerp(1f, Begins, left * left * left);
            _picture.SetTint(new Color(_tint.r, _tint.g, _tint.b, _cover * Mathf.Clamp01(share / Thickest) * left * Mathf.Sqrt(left)));
        }
    }
}
