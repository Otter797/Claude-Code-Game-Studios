using UnityEngine;

namespace Gravelight.Raid
{
    /// <summary>An open exit. Holding interact here for RaidConfig.ExtractHoldTime extracts.</summary>
    public sealed class ExitPoint : MonoBehaviour
    {
        [SerializeField] private Renderer[] _glow;
        [SerializeField] private Color _color = Color.green;

        private MaterialPropertyBlock _block;

        /// <summary>Point the player looks at to interact.</summary>
        public Vector3 InteractPoint => transform.position + Vector3.up * 1.2f;

        /// <summary>Sets up the exit (used by ArenaBuilder).</summary>
        public void Configure(Renderer[] glow, Color color)
        {
            _glow = glow;
            _color = color;
        }

        private void Update()
        {
            if (_glow == null) return;
            _block ??= new MaterialPropertyBlock();
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 3f);
            Color c = _color * pulse;
            c.a = 1f;
            foreach (Renderer r in _glow)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetColor("_BaseColor", c);
                _block.SetColor("_Color", c);
                r.SetPropertyBlock(_block);
            }
        }
    }
}
