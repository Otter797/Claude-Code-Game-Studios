using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>An iron gate across a doorway; the fighter's winch raises it.</summary>
    public sealed class Portcullis : MonoBehaviour
    {
        [SerializeField] private Collider _blocker;
        [SerializeField] private Transform _bars;
        [SerializeField] private float _raiseHeight = 3.2f;
        // How fast it goes up and how fast it sinks, metres a second.
        private const float Rises = 1.5f, Sinks = 3f;
        private float _raised, _held;

        /// <summary>True once raised.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>How far its bars are up now, metres.</summary>
        public float Raised => _raised;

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

        /// <summary>
        /// Holds the bars up by a <paramref name="share"/> of their way, for as long as nobody says otherwise: with 0 they sink again. The
        /// doorway stays shut meanwhile. Once the gate is open it stays open.
        /// </summary>
        public void Lift(float share) => _held = Mathf.Clamp01(share);

        private void Update()
        {
            float to = IsOpen ? _raiseHeight : _held * _raiseHeight;
            if (_bars == null || _raised == to) return;
            float now = Mathf.MoveTowards(_raised, to, (to > _raised ? Rises : Sinks) * Time.deltaTime);
            _bars.localPosition += Vector3.up * (now - _raised);
            _raised = now;
        }
    }
}
