using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Raid
{
    /// <summary>
    /// A locked door anyone can pick (the postern into the treasury): it blocks its doorway until
    /// the lock is picked, then swings open on its hinge. The lock tier is fixed by the layout.
    /// </summary>
    public sealed class LockedDoor : MonoBehaviour
    {
        // Flat against the side of its doorway: it hangs in the middle of a thick wall, and further round it would be in the frame's post.
        private const float OpenAngle = 90f;

        [SerializeField] private Transform _hinge;
        [SerializeField] private LockTier _tier = LockTier.Master;
        [SerializeField] private string _displayName = "Postern door";
        private float _angle;

        /// <summary>True once the lock has been picked.</summary>
        public bool IsOpen { get; private set; }
        /// <summary>How hard the lock is.</summary>
        public LockTier Tier => _tier;
        /// <summary>Shown in prompts.</summary>
        public string DisplayName => _displayName;
        /// <summary>Point the player looks at to interact (the keyhole).</summary>
        public Vector3 InteractPoint => transform.position + Vector3.up * 1.1f;

        /// <summary>Sets up the door (used by the manor builder).</summary>
        public void Configure(Transform hinge, LockTier tier, string displayName)
        {
            _hinge = hinge;
            _tier = tier;
            _displayName = displayName;
        }

        /// <summary>+1 or -1: which way the door swings (set when it opens).</summary>
        public int SwingSign { get; private set; } = 1;

        /// <summary>Unlocks and swings the door open, away from <paramref name="opener"/> so it never opens into them.</summary>
        public void Open(Vector3 opener)
        {
            // A positive turn about Y carries the panel towards the door's local -Z.
            SwingSign = transform.InverseTransformPoint(opener).z < 0f ? -1 : 1;
            IsOpen = true;
        }

        /// <summary>Unlocks and swings the door open towards its local -Z.</summary>
        public void Open() => IsOpen = true;

        private void Update()
        {
            if (!IsOpen || _hinge == null || _angle >= OpenAngle) return;
            _angle = Mathf.MoveTowards(_angle, OpenAngle, 160f * Time.deltaTime);
            _hinge.localRotation = Quaternion.Euler(0f, _angle * SwingSign, 0f);
            if (_angle >= OpenAngle) Game.ManorNavigator.DoorOpened(transform.position);
        }
    }
}
