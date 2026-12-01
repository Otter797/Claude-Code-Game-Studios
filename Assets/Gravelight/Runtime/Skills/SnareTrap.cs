using Gravelight.Enemies;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>A ranger's snare on the floor: roots the first enemy to step in it, then is spent.</summary>
    public sealed class SnareTrap : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private float _radius;
        private float _root;
        private float _life;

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
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, new Color(0.3f, 0.26f, 0.2f));
            for (int i = 0; i < 8; i++)
            {
                GameObject jaw = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(jaw.GetComponent<Collider>());
                jaw.transform.SetParent(trap.transform, false);
                float a = i * Mathf.PI / 4f;
                jaw.transform.localPosition = new Vector3(Mathf.Cos(a) * radius * 0.6f, 0.05f, Mathf.Sin(a) * radius * 0.6f);
                jaw.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                jaw.transform.localScale = new Vector3(0.08f, 0.1f, radius * 0.5f);
                jaw.GetComponent<Renderer>().SetPropertyBlock(block);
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
                Destroy(gameObject);
                return;
            }
        }
    }
}
