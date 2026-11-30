using UnityEngine;

namespace Gravelight.Raid
{
    /// <summary>
    /// A way out. Open: it glows and holding interact for RaidConfig.ExtractHoldTime extracts.
    /// Barred: grey, with bars across the gap. The raid opens RaidConfig.OpenExitCount exits at random.
    /// </summary>
    public sealed class ExitPoint : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private string _displayName = "Exit";
        [SerializeField] private Renderer[] _glow;
        [SerializeField] private Color _openColor = Color.green;
        [SerializeField] private Color _closedColor = Color.grey;
        [SerializeField] private GameObject _bars;
        [SerializeField] private bool _isOpen = true;

        private MaterialPropertyBlock _block;

        /// <summary>Name shown to the player.</summary>
        public string DisplayName => _displayName;
        /// <summary>True when the player can extract here this raid.</summary>
        public bool IsOpen => _isOpen;
        /// <summary>Point the player looks at to interact.</summary>
        public Vector3 InteractPoint => transform.position + Vector3.up * 1.2f;

        /// <summary>Sets up the exit (used by ArenaBuilder).</summary>
        public void Configure(string displayName, Renderer[] glow, Color openColor, Color closedColor, GameObject bars)
        {
            _displayName = displayName;
            _glow = glow;
            _openColor = openColor;
            _closedColor = closedColor;
            _bars = bars;
            SetOpen(true);
        }

        /// <summary>Opens or bars the exit.</summary>
        public void SetOpen(bool open)
        {
            _isOpen = open;
            if (_bars != null) _bars.SetActive(!open);
            if (!open) Tint(_closedColor);
        }

        private void Update()
        {
            if (!_isOpen) return;
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 3f);
            Color c = _openColor * pulse;
            c.a = 1f;
            Tint(c);
        }

        private void Tint(Color c)
        {
            if (_glow == null) return;
            _block ??= new MaterialPropertyBlock();
            foreach (Renderer r in _glow)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, c);
                _block.SetColor(ColorId, c);
                r.SetPropertyBlock(_block);
            }
        }
    }
}
