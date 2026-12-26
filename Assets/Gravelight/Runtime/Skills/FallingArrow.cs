using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>
    /// One arrow of a volley: it comes down out of the air at a slant and stands in the floor for a while. It is only
    /// something to see; <see cref="VolleyRain"/> does the harm.
    /// <example><code>
    /// FallingArrow.Drop(spotOnTheFloor, new Vector3(0.3f, 1f, 0f), lands: 0.4f);
    /// </code></example>
    /// </summary>
    public sealed class FallingArrow : MonoBehaviour
    {
        // How fast it comes, metres a second; from how high up at most; how deep it goes in; how long it stays, seconds.
        private const float Speed = 34f, High = 12f, Depth = 0.07f, Stays = 6f;

        private Vector3 _along;
        private float _left, _wait, _age;
        private bool _lost;
        private GameObject _model;

        /// <summary>An arrow that comes down on <paramref name="ground"/>, <paramref name="lands"/> seconds from now. False when the project has no arrow.</summary>
        /// <param name="from">Which way it comes from, seen from the ground.</param>
        public static bool Drop(Vector3 ground, Vector3 from, float lands)
        {
            FxLibrary fx = FxLibrary.Instance;
            if (fx == null || fx.Arrow == null) return false;
            from.Normalize();
            // From under the ceiling, or out of the open sky; and into the first thing in its way.
            Vector3 foot = ground + Vector3.up * 0.3f;
            float up = BloodFx.Solid(foot, from, High, out RaycastHit roof) ? roof.distance : High;
            Vector3 top = foot + from * Mathf.Max(0.1f, up - fx.ArrowLength);
            if (!Physics.Raycast(top, -from, out RaycastHit end, High + 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;

            var arrow = new GameObject("FallingArrow").AddComponent<FallingArrow>();
            GameObject model = Instantiate(fx.Arrow, arrow.transform);
            Bounds b = ModelFit.LocalBounds(arrow.transform, model);
            float fit = b.size.z > 0f ? fx.ArrowLength / b.size.z : 1f;
            model.transform.localScale *= fit;
            model.transform.localPosition = Vector3.back * (b.max.z * fit);   // its point is where the arrow is
            model.SetActive(false);
            arrow._model = model;
            arrow._along = -from;
            arrow._left = end.distance + Depth;
            arrow._wait = lands - arrow._left / Speed;
            // It does not stand in someone who walks on.
            arrow._lost = end.collider.GetComponentInParent<BanditAI>() != null || end.collider.GetComponentInParent<FighterController>() != null;
            arrow.transform.SetPositionAndRotation(top, Quaternion.LookRotation(-from) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
            return true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _wait -= dt;
            if (_wait > 0f) return;
            if (_left > 0f)
            {
                _model.SetActive(true);
                float step = Mathf.Min(Speed * Mathf.Min(dt, -_wait), _left);
                _wait = 0f;
                transform.position += _along * step;
                _left -= step;
                if (_left <= 0f && _lost) Destroy(gameObject);
                return;
            }
            _age += dt;
            if (_age >= Stays) Destroy(gameObject);
        }
    }
}
