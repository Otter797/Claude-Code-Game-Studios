using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>
    /// Short-lived placeholder effects for spells (an expanding burst, a bolt between two points),
    /// built from primitives tinted with a property block, until real VFX arrive.
    /// <example><code>
    /// SpellFx.Burst(point, 3f, Color.red, 0.25f);
    /// </code></example>
    /// </summary>
    public sealed class SpellFx : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private float _life;
        private float _age;
        private float _growTo;
        private bool _grow;

        /// <summary>A sphere that grows to <paramref name="radius"/> and vanishes after <paramref name="seconds"/>.</summary>
        public static SpellFx Burst(Vector3 centre, float radius, Color color, float seconds)
        {
            SpellFx fx = Make(PrimitiveType.Sphere, "Burst", color, seconds);
            fx.transform.position = centre;
            fx.transform.localScale = Vector3.one * 0.2f;
            fx._grow = true;
            fx._growTo = radius * 2f;
            return fx;
        }

        /// <summary>A thin bar from <paramref name="from"/> to <paramref name="to"/> that lasts <paramref name="seconds"/>.</summary>
        public static SpellFx Bolt(Vector3 from, Vector3 to, Color color, float seconds)
        {
            SpellFx fx = Make(PrimitiveType.Cube, "Bolt", color, seconds);
            Vector3 d = to - from;
            fx.transform.position = (from + to) * 0.5f;
            if (d.sqrMagnitude > 0.0001f) fx.transform.rotation = Quaternion.LookRotation(d);
            fx.transform.localScale = new Vector3(0.06f, 0.06f, d.magnitude);
            return fx;
        }

        private static SpellFx Make(PrimitiveType type, string name, Color color, float seconds)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            block.SetColor(ColorId, color);
            r.SetPropertyBlock(block);
            var fx = go.AddComponent<SpellFx>();
            fx._life = Mathf.Max(0.02f, seconds);
            return fx;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_grow) transform.localScale = Vector3.one * Mathf.Lerp(0.2f, _growTo, Mathf.Clamp01(_age / _life));
            if (_age >= _life) Destroy(gameObject);
        }
    }
}
