using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Colours a placeholder part when it loads. Material property blocks are not saved with a
    /// scene, so parts built in the editor carry their colour here and apply it on Awake.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class GreyboxTint : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private Color _color = Color.grey;

        /// <summary>Sets and applies the colour.</summary>
        public void SetColor(Color color)
        {
            _color = color;
            Apply();
        }

        private void Awake() => Apply();

        private void Apply()
        {
            var r = GetComponent<Renderer>();
            if (r == null) return;
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, _color);
            block.SetColor(ColorId, _color);
            r.SetPropertyBlock(block);
        }
    }
}
