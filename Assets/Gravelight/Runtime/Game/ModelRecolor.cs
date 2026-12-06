using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Repaints a placed model in one flat base colour each time it loads (property blocks are not
    /// saved with a scene). Added by <see cref="ModelFit.Recolor"/>.
    /// </summary>
    public sealed class ModelRecolor : MonoBehaviour
    {
        /// <summary>The base colour the model's renderers are given.</summary>
        public Color Color;

        private void Awake() => ModelFit.ApplyColor(gameObject, Color);
    }
}
