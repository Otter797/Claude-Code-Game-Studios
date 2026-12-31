using UnityEngine;

namespace Gravelight.Enemies
{
    /// <summary>
    /// How someone stands who has fallen asleep on their feet: the head sunk on the breast, the sword arm hanging, and the sword with its point on the
    /// floor before them. It is put over what their clip does, each frame after that, and woken they come out of it in a moment. A body that has no
    /// such bones stands as its clip has it.
    /// </summary>
    internal sealed class SleepPose
    {
        // How far the neck and the head are bowed beyond what the clip does, and how far the head leans to one side, degrees.
        private const float NeckBows = 13f, HeadBows = 19f, HeadLeans = 8f;
        // Which way the arm hangs, and where the sword points besides down: to their right, up, and ahead of them.
        private static readonly Vector3 UpperHangs = new Vector3(0.27f, -1f, -0.02f), ForeHangs = new Vector3(0.12f, -1f, -0.12f), Ahead = new Vector3(0.22f, 0f, 1f);
        private const float OffFloor = 0.006f;   // the sword's point, metres
        private const float WakesIn = 0.3f;   // seconds

        private const int Neck = 0, Head = 1, Upper = 2, Fore = 3, Hand = 4;
        private static readonly string[] Names = { "Neck", "Head", "RightArm", "RightForeArm", "RightHand" };

        private readonly Transform _body, _otherArm, _sword;
        private readonly Transform[] _bones = new Transform[Names.Length];
        private readonly Quaternion[] _was = new Quaternion[Names.Length], _set = new Quaternion[Names.Length];
        private readonly float _long;   // from the fist to the sword's point, metres
        private float _share = 1f;

        /// <param name="body">Stands on the floor.</param>
        internal SleepPose(Transform body, Transform model)
        {
            _body = body;
            foreach (Transform bone in model.GetComponentsInChildren<Transform>(true))
            {
                string name = Plain(bone.name);
                for (int i = 0; i < Names.Length; i++) if (_bones[i] == null && name == Names[i]) _bones[i] = bone;
                if (_otherArm == null && name == "LeftArm") _otherArm = bone;
            }
            for (int i = 0; i < _bones.Length; i++) if (_bones[i] != null) _was[i] = _set[i] = _bones[i].localRotation;
            _sword = _bones[Hand] != null ? _bones[Hand].Find("Sword") : null;
            if (_sword != null) _long = Reach(_sword) * _sword.lossyScale.z;
        }

        // How far a sword goes ahead of the fist, in the measure of its holder: by the boxes of its meshes, for a renderer's box grows as it is turned.
        private static float Reach(Transform sword)
        {
            float far = 0f;
            foreach (MeshFilter piece in sword.GetComponentsInChildren<MeshFilter>(true))
            {
                if (piece.sharedMesh == null) continue;
                Bounds box = piece.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? box.min.x : box.max.x, (i & 2) == 0 ? box.min.y : box.max.y, (i & 4) == 0 ? box.min.z : box.max.z);
                    far = Mathf.Max(far, sword.InverseTransformPoint(piece.transform.TransformPoint(corner)).z);
                }
            }
            return far;
        }

        // "mixamorig:RightArm_033" is the RightArm.
        private static string Plain(string name)
        {
            int from = name.IndexOf(':') + 1, to = name.LastIndexOf('_');
            return to > from ? name.Substring(from, to - from) : name.Substring(from);
        }

        /// <summary>Puts them into it, or takes them out of it. To be asked for each frame once their clip has posed them.</summary>
        internal void Stand(bool asleep, float dt)
        {
            _share = Mathf.MoveTowards(_share, asleep ? 1f : 0f, dt / WakesIn);
            // A clip that stands still may leave the bones as they were set last: then they are bent anew from where it had them.
            for (int i = 0; i < _bones.Length; i++)
            {
                if (_bones[i] == null) continue;
                if (Same(_bones[i].localRotation, _set[i])) _bones[i].localRotation = _was[i];
                _was[i] = _bones[i].localRotation;
            }
            if (_share > 0f) Bend(Mathf.SmoothStep(0f, 1f, _share));
            for (int i = 0; i < _bones.Length; i++) if (_bones[i] != null) _set[i] = _bones[i].localRotation;
        }

        private static bool Same(Quaternion a, Quaternion b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w;

        private void Bend(float share)
        {
            Vector3 right = _otherArm != null && _bones[Upper] != null ? Vector3.ProjectOnPlane(_bones[Upper].position - _otherArm.position, Vector3.up) : _body.right;
            Quaternion facing = Quaternion.LookRotation(Vector3.Cross(right.normalized, Vector3.up));
            if (_bones[Neck] != null) Turn(_bones[Neck], Quaternion.AngleAxis(NeckBows, facing * Vector3.right), share);
            if (_bones[Head] != null) Turn(_bones[Head], Quaternion.AngleAxis(HeadLeans, facing * Vector3.forward) * Quaternion.AngleAxis(HeadBows, facing * Vector3.right), share);
            if (_bones[Upper] == null || _bones[Fore] == null || _bones[Hand] == null) return;
            Turn(_bones[Upper], Quaternion.FromToRotation(_bones[Fore].position - _bones[Upper].position, facing * UpperHangs), share);
            Turn(_bones[Fore], Quaternion.FromToRotation(_bones[Hand].position - _bones[Fore].position, facing * ForeHangs), share);
            if (_sword == null || _long < 0.1f) return;
            for (int i = 0; i < 3; i++)   // the fist goes along with the hand, so it takes a few to find the floor
            {
                float down = Mathf.Clamp((_sword.position.y - _body.position.y - OffFloor) / _long, 0f, 0.999f);
                Vector3 way = (facing * Ahead).normalized * Mathf.Sqrt(1f - down * down) + Vector3.down * down;
                Turn(_bones[Hand], Quaternion.FromToRotation(_sword.forward, way), share);
            }
        }

        private static void Turn(Transform bone, Quaternion by, float share) => bone.rotation = Quaternion.Slerp(Quaternion.identity, by, share) * bone.rotation;
    }
}
