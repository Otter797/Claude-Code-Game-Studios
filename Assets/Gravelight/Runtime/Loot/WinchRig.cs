using System;
using Gravelight.Config;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>
    /// The winch as one sees it: its wheel with eight spokes at each end, the iron catch that lies across those at the left end, and the gate that
    /// hangs on it. It knows no rules: <see cref="WinchGame"/> tells it how far the wheel is turned. The catch is put on when a raid begins, see
    /// <see cref="Fit"/>. Who turns it stands at its side and hauls the spokes down to themselves; what is said here of places on it is in their
    /// frame, with 0 in the middle of the wheel: X to their right, Y up, Z away from them.
    /// </summary>
    public sealed class WinchRig : MonoBehaviour
    {
        /// <summary>From one spoke to the next, degrees.</summary>
        public const float Step = 45f;
        /// <summary>How high a spoke stands that is under the catch: degrees over the level, on the side of who turns it.</summary>
        public const float Catches = 45f;
        // How far each crown of spokes is from the middle, where on a spoke the fist is, and half a spoke's thickness there, metres.
        private const float Crown = 0.25f, HeldAt = 0.212f, Thick = 0.0125f;
        // The knuckles face away from who turns it, and this much of that towards the other hand.
        private const float Inwards = 0.3f, Play = 16f;
        // How far the catch has fallen between two spokes, degrees; and how its nose shines when a spoke lifts it.
        private const float Falls = 5.2f, Shines = 2.2f;
        private static readonly Color ShineColor = new Color(1f, 0.7f, 0.36f);
        // How fast the wheel runs back when nobody holds it, degrees a second: as fast as the gate sinks.
        private const float RunsBack = 250f;
        private static readonly int GlowId = Shader.PropertyToID("_EmissiveColor");

        private Transform _wheel, _frame;
        private Transform[] _catch;
        private Renderer _nose;
        private Quaternion _own;
        private Portcullis _gate;
        private MaterialPropertyBlock _shows;
        private float _shine;
        private bool _up;

        /// <summary>Someone is at work on it.</summary>
        public bool Worked { get; internal set; }
        /// <summary>How far the wheel has been hauled round, degrees.</summary>
        public float Turned { get; private set; }
        /// <summary>How far a spoke lifts the catch: 0 = it has fallen between two of them, 1 = it lies on one.</summary>
        public float Lifted { get; private set; }
        /// <summary>Where the middle of its wheel is, turned like who stands at it.</summary>
        public Transform Frame => _frame;
        /// <summary>The middle of the gateway, a little lower than the eyes, in the world.</summary>
        public Vector3 Gateway => _gate != null ? _gate.transform.position + Vector3.up * 1.3f : _frame.TransformPoint(Vector3.forward * 3f);

        /// <summary>Puts the catch on the winch under <paramref name="visual"/>. Returns null when that has no wheel, or when there is no catch for it.</summary>
        public static WinchRig Fit(Transform visual, LootConfig config, Portcullis gate)
        {
            if (visual.TryGetComponent(out WinchRig before)) return before;
            Transform wheel = Array.Find(visual.GetComponentsInChildren<Transform>(), t => t.name.StartsWith("Wheel", StringComparison.Ordinal));
            if (wheel == null || config.WinchCatchModel == null || config.WinchCapsModel == null) return null;
            var rig = visual.gameObject.AddComponent<WinchRig>();
            (rig._wheel, rig._own, rig._gate, rig._shows) = (wheel, wheel.localRotation, gate, new MaterialPropertyBlock());
            // The model's wheel turns about its X, which runs to the right of who turns it; its Y comes towards them, its Z is up.
            rig._frame = new GameObject("WinchFrame").transform;
            rig._frame.SetParent(visual, false);
            rig._frame.SetPositionAndRotation(wheel.position, wheel.rotation * Quaternion.LookRotation(Vector3.down, Vector3.forward));
            Transform caught = rig.PutOn(config.WinchCatchModel), caps = rig.PutOn(config.WinchCapsModel);
            caps.SetParent(wheel, true);
            rig._catch = Array.FindAll(caught.GetComponentsInChildren<Transform>(), t => t.name.StartsWith("Catch", StringComparison.Ordinal));
            rig._nose = caught.Find("CatchNose").GetComponent<Renderer>();
            rig.Catch(1f, 0f);
            return rig;
        }

        private Transform PutOn(GameObject model)
        {
            Transform thing = Instantiate(model, _frame, false).transform;
            thing.name = model.name;
            uint lit = _wheel.GetComponentInChildren<Renderer>().renderingLayerMask;
            foreach (Renderer r in thing.GetComponentsInChildren<Renderer>()) r.renderingLayerMask = lit;
            return thing;
        }

        /// <summary>Turns the wheel: so many degrees hauled since it was let alone.</summary>
        internal void Turn(float hauled)
        {
            Turned = hauled;
            _wheel.localRotation = _own * Quaternion.AngleAxis(-hauled, Vector3.right);
        }

        /// <summary>Lifts the catch, and lets its nose shine by a share.</summary>
        internal void Catch(float lifted, float shine)
        {
            Lifted = lifted;
            Quaternion lies = Quaternion.AngleAxis(-Falls * (1f - lifted), Vector3.right);
            foreach (Transform part in _catch) part.localRotation = lies;
            if (Mathf.Approximately(shine, _shine)) return;
            _shine = shine;
            _nose.GetPropertyBlock(_shows);
            _shows.SetColor(GlowId, ShineColor * (Shines * shine));
            _nose.SetPropertyBlock(_shows);
        }

        /// <summary>Raises the gate by a share of its way. The doorway stays shut until it is up for good.</summary>
        internal void Raise(float share)
        {
            if (_gate != null) _gate.Lift(share);
        }

        /// <summary>A hand on the spoke of its side that stands so high, degrees over the level.</summary>
        /// <param name="off">How far the hand is from there, metres.</param>
        internal HandGrip Held(bool left, float high, Vector3 off, float open)
        {
            Vector3 along = Along(high), over = new Vector3(left ? Inwards : -Inwards, Mathf.Cos(high * Mathf.Deg2Rad), Mathf.Sin(high * Mathf.Deg2Rad));
            return new HandGrip
            {
                At = OnSpoke(left, high, HeldAt) + _frame.TransformVector(off), Along = _frame.TransformDirection(along), Edge = _frame.TransformDirection(over),
                Radius = Thick, Play = Play, Open = open,
            };
        }

        /// <summary>A place on the spoke of that side that stands so high, so far out from the middle, in the world.</summary>
        public Vector3 OnSpoke(bool left, float high, float far) => _frame.TransformPoint(Vector3.right * (left ? -Crown : Crown) + Along(high) * far);

        private static Vector3 Along(float high) => new Vector3(0f, Mathf.Sin(high * Mathf.Deg2Rad), -Mathf.Cos(high * Mathf.Deg2Rad));

        /// <summary>Nobody holds it any more: the wheel runs back, and the gate sinks with it.</summary>
        internal void Rest()
        {
            Worked = false;
            Raise(0f);
            Catch(1f, 0f);
        }

        /// <summary>The gate is up, and the catch holds it there.</summary>
        internal void Settle()
        {
            (Worked, _up) = (false, true);
            Turn(Mathf.Round(Turned / Step) * Step);
            Catch(1f, 0f);
        }

        private void Update()
        {
            if (Worked || _up || Turned == 0f) return;
            Turn(Mathf.MoveTowards(Turned, 0f, RunsBack * Time.deltaTime));
        }
    }
}
