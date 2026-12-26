using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>An iron gate across a doorway; the fighter's winch raises it.</summary>
    public sealed class Portcullis : MonoBehaviour
    {
        [SerializeField] private Collider _blocker;
        [SerializeField] private Transform _bars;
        [SerializeField] private float _raiseHeight = 3.2f;
        private float _raised;

        /// <summary>True once raised.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Sets up the gate (used by the level builder).</summary>
        public void Configure(Collider blocker, Transform bars, float raiseHeight)
        {
            _blocker = blocker;
            _bars = bars;
            _raiseHeight = raiseHeight;
        }

        /// <summary>Raises the gate: the doorway is passable.</summary>
        public void Open()
        {
            IsOpen = true;
            if (_blocker != null) _blocker.enabled = false;
            Game.ManorNavigator.DoorOpened(transform.position);
        }

        private void Update()
        {
            if (!IsOpen || _bars == null || _raised >= _raiseHeight) return;
            float step = Mathf.Min(_raiseHeight - _raised, 1.5f * Time.deltaTime);
            _raised += step;
            _bars.localPosition += Vector3.up * step;
        }
    }
}
