using Gravelight.Enemies;
using Gravelight.Game;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>
    /// A ranger's snare on the floor: roots the first enemy to step in it, then is spent. It snaps shut on that enemy's
    /// leg and holds it for as long (see <see cref="SprungSnare"/>).
    /// </summary>
    public sealed class SnareTrap : MonoBehaviour
    {
        private static readonly Color Plain = new Color(0.3f, 0.26f, 0.2f);
        private float _radius;
        private float _root;
        private float _life;
        private Transform _model;

        /// <summary>The bandit it caught, or null.</summary>
        public BanditAI Caught { get; private set; }

        /// <summary>Sets a snare on the floor at <paramref name="position"/>.</summary>
        public static SnareTrap Place(Vector3 position, float radius, float rootSeconds, float lifetime)
        {
            var trap = new GameObject("SnareTrap").AddComponent<SnareTrap>();
            trap.transform.position = position;
            trap._radius = radius;
            trap._root = rootSeconds;
            trap._life = lifetime;
            FxLibrary fx = FxLibrary.Instance;
            if (fx != null && fx.Snare != null)
            {
                trap._model = Instantiate(fx.Snare, trap.transform).transform;
                Vector3 size = ModelFit.LocalBounds(trap.transform, trap._model.gameObject).size;
                trap._model.localScale *= fx.SnareSize / Mathf.Max(size.x, size.z, 0.01f);
                trap._model.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                return trap;
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Transform jaw = RuntimeLit.Shape(PrimitiveType.Cube, trap.transform, new Vector3(0.08f, 0.1f, radius * 0.5f), Plain).transform;
                jaw.localPosition = new Vector3(Mathf.Cos(a) * radius * 0.6f, 0.05f, Mathf.Sin(a) * radius * 0.6f);
                jaw.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
            }
            return trap;
        }

        private void Update()
        {
            _life -= Time.deltaTime;
            if (_life <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            float sqr = _radius * _radius;
            Vector3 c = transform.position;
            foreach (BanditAI b in BanditAI.Living)
            {
                Vector3 d = b.transform.position - c;
                d.y = 0f;
                if (d.sqrMagnitude > sqr) continue;
                b.Root(_root);
                Caught = b;
                if (_model != null) SprungSnare.Shut(_model, b, _root);
                Destroy(gameObject);
                return;
            }
        }
    }
}
