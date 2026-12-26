using System.Collections.Generic;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Combat
{
    /// <summary>
    /// A body's hit zones in the world, for blades and projectiles: head, torso, arms, legs. When a
    /// rigged model is under it, the zones ride its bones (Mixamo names); otherwise they are laid out
    /// from the body's height (<see cref="BodyLayout"/>), shrinking when it crouches.
    /// </summary>
    public sealed class HitBody : MonoBehaviour
    {
        /// <summary>The kind of body.</summary>
        public enum Shape { Humanoid, Quadruped }

        [SerializeField] private Shape _shape = Shape.Humanoid;
        [SerializeField] private float _height = 1.8f;
        [SerializeField] private float _length = 1.2f;

        private readonly List<ZoneCapsule> _world = new List<ZoneCapsule>(8);
        private CharacterController _controller;
        private Bones _bones;
        private bool _searched;
        private ZoneCapsule[] _layout;
        private float _layoutHeight = -1f;
        private int _frame = -1;

        private static readonly List<HitBody> AllBodies = new List<HitBody>();

        /// <summary>Every enabled body.</summary>
        public static IReadOnlyList<HitBody> All => AllBodies;

        private IDamageable _owner;

        /// <summary>The thing this body belongs to (player or enemy).</summary>
        public IDamageable Owner => _owner ??= GetComponentInParent<IDamageable>();

        /// <summary>True when the zones follow a rig's bones.</summary>
        public bool FollowsBones => Rig() != null;

        /// <summary>Sets the body's kind and size (metres; length only matters for a quadruped).</summary>
        public void Configure(Shape shape, float height, float length = 1.2f)
        {
            _shape = shape;
            _height = height;
            _length = length;
            _layout = null;
            _searched = false;
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
        }

        private void OnEnable() => AllBodies.Add(this);
        private void OnDisable() => AllBodies.Remove(this);

        /// <summary>The zones where the body is now, in world space.</summary>
        public IReadOnlyList<ZoneCapsule> Zones()
        {
            if (_frame == Time.frameCount && _world.Count > 0) return _world;
            _frame = Time.frameCount;
            _world.Clear();
            Bones rig = Rig();
            if (rig != null && rig.Fill(_world)) return _world;
            _world.Clear();

            float scale = transform.lossyScale.y;
            float height = _height * scale;
            if (_controller != null && _shape == Shape.Humanoid) height = _controller.height * scale;
            if (_layout == null || !Mathf.Approximately(height, _layoutHeight))
            {
                _layout = _shape == Shape.Humanoid ? BodyLayout.Humanoid(height) : BodyLayout.Quadruped(_length * scale, height);
                _layoutHeight = height;
            }
            Vector3 feet = transform.position;
            if (_controller != null) feet = transform.TransformPoint(_controller.center) - Vector3.up * (_controller.height * 0.5f * transform.lossyScale.y);
            Quaternion yaw = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            foreach (ZoneCapsule z in _layout)
                _world.Add(new ZoneCapsule(ToVec(feet + yaw * ToVector(z.A)), ToVec(feet + yaw * ToVector(z.B)), z.Radius, z.Zone));
            return _world;
        }

        /// <summary>
        /// True when a blade from <paramref name="hand"/> to <paramref name="tip"/> touches this body;
        /// gives the zone and the world point of contact.
        /// </summary>
        public bool Touch(Vector3 hand, Vector3 tip, float bladeRadius, out HitZone zone, out Vector3 point)
        {
            bool hit = ZoneHits.Touch(ToVec(hand), ToVec(tip), bladeRadius, Zones(), out zone, out float along);
            point = Vector3.Lerp(hand, tip, along);
            return hit;
        }

        /// <summary>The first body (other than <paramref name="ignore"/>) a blade touches, nearest the hand.</summary>
        public static HitBody FirstTouched(Vector3 hand, Vector3 tip, float bladeRadius, IDamageable ignore, ICollection<IDamageable> skip,
            out HitZone zone, out Vector3 point)
        {
            HitBody best = null;
            zone = HitZone.Torso;
            point = tip;
            float bestAlong = float.MaxValue;
            for (int i = 0; i < AllBodies.Count; i++)
            {
                HitBody b = AllBodies[i];
                if (b == null || b.Owner == null || ReferenceEquals(b.Owner, ignore) || b.Owner.IsDead) continue;
                if (skip != null && skip.Contains(b.Owner)) continue;
                // Cheap reject: too far from the blade to matter.
                Vector3 c = b.transform.position;
                if ((c - hand).sqrMagnitude > (tip - hand).sqrMagnitude + 9f) continue;
                if (!ZoneHits.Touch(ToVec(hand), ToVec(tip), bladeRadius, b.Zones(), out HitZone z, out float along)) continue;
                if (along >= bestAlong) continue;
                bestAlong = along;
                best = b;
                zone = z;
                point = Vector3.Lerp(hand, tip, along);
            }
            return best;
        }

        private Bones Rig()
        {
            if (_shape != Shape.Humanoid) return null;
            if (!_searched)
            {
                _searched = true;
                _bones = Bones.Find(transform);
            }
            return _bones;
        }

        internal static Vec3 ToVec(Vector3 v) => new Vec3(v.x, v.y, v.z);
        internal static Vector3 ToVector(Vec3 v) => new Vector3(v.X, v.Y, v.Z);

        // A humanoid rig's bones (Mixamo names, any prefix or suffix).
        private sealed class Bones
        {
            private Transform _head, _neck, _hips, _chest;
            private readonly Transform[] _arm = new Transform[2], _fore = new Transform[2], _hand = new Transform[2];
            private readonly Transform[] _upLeg = new Transform[2], _leg = new Transform[2], _foot = new Transform[2];

            public static Bones Find(Transform root)
            {
                var b = new Bones();
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    string n = Name(t.name);
                    if (n == null) continue;
                    switch (n)
                    {
                        case "head": b._head = t; break;
                        case "neck": b._neck = t; break;
                        case "hips": b._hips = t; break;
                        case "spine2": b._chest = t; break;
                        case "leftarm": b._arm[0] = t; break;
                        case "rightarm": b._arm[1] = t; break;
                        case "leftforearm": b._fore[0] = t; break;
                        case "rightforearm": b._fore[1] = t; break;
                        case "lefthand": b._hand[0] = t; break;
                        case "righthand": b._hand[1] = t; break;
                        case "leftupleg": b._upLeg[0] = t; break;
                        case "rightupleg": b._upLeg[1] = t; break;
                        case "leftleg": b._leg[0] = t; break;
                        case "rightleg": b._leg[1] = t; break;
                        case "leftfoot": b._foot[0] = t; break;
                        case "rightfoot": b._foot[1] = t; break;
                    }
                }
                if (b._head == null || b._hips == null || b._neck == null) return null;
                for (int i = 0; i < 2; i++)
                    if (b._arm[i] == null || b._fore[i] == null || b._hand[i] == null || b._upLeg[i] == null || b._leg[i] == null || b._foot[i] == null) return null;
                return b;
            }

            // "mixamorig:LeftForeArm_010" -> "leftforearm"; null for names that are not bones we use.
            private static string Name(string raw)
            {
                string n = raw;
                int colon = n.LastIndexOf(':');
                if (colon >= 0) n = n.Substring(colon + 1);
                int underscore = n.IndexOf('_');
                if (underscore > 0) n = n.Substring(0, underscore);
                return n.ToLowerInvariant();
            }

            public bool Fill(List<ZoneCapsule> zones)
            {
                if (_head == null) return false;
                float height = Mathf.Max(0.5f, _head.position.y - Mathf.Min(_foot[0].position.y, _foot[1].position.y) + 0.12f);
                float s = height / 1.75f;   // radii scale with the model
                Vector3 neck = _neck.position, head = _head.position;
                Vector3 headCentre = head + (head - neck).normalized * 0.07f * s;
                zones.Add(new ZoneCapsule(ToVec(headCentre), ToVec(headCentre), 0.12f * s, HitZone.Head));
                Vector3 chest = _chest != null ? _chest.position : Vector3.Lerp(_hips.position, neck, 0.7f);
                zones.Add(new ZoneCapsule(ToVec(_hips.position + Vector3.up * 0.05f * s), ToVec(Vector3.Lerp(chest, neck, 0.5f)), 0.18f * s, HitZone.Torso));
                for (int i = 0; i < 2; i++)
                {
                    zones.Add(new ZoneCapsule(ToVec(_arm[i].position), ToVec(_fore[i].position), 0.065f * s, HitZone.Arm));
                    zones.Add(new ZoneCapsule(ToVec(_fore[i].position), ToVec(_hand[i].position), 0.055f * s, HitZone.Arm));
                    zones.Add(new ZoneCapsule(ToVec(_upLeg[i].position), ToVec(_leg[i].position), 0.09f * s, HitZone.Leg));
                    zones.Add(new ZoneCapsule(ToVec(_leg[i].position), ToVec(_foot[i].position), 0.07f * s, HitZone.Leg));
                }
                return true;
            }
        }
    }
}
