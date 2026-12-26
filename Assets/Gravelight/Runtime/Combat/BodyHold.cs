using Gravelight.Config;
using Gravelight.Enemies;
using UnityEngine;

namespace Gravelight.Combat
{
    /// <summary>
    /// Where an arrow comes to rest in someone, and what of them carries it along: the bone under the skin it went in by, or their
    /// shield. What decides whether it hits are zones wider than the body, so its flight is moved over to go through the nearest
    /// place of the skin as it is drawn. Main thread only.
    /// <example><code>
    /// BodyHold.Find(enemy, arrow.position, arrow.forward, out Vector3 point, out Transform bone);
    /// arrow.position = point;
    /// arrow.SetParent(bone, true);
    /// </code></example>
    /// </summary>
    public static class BodyHold
    {
        /// <summary>What a shield is called, on every model that carries one.</summary>
        public const string ShieldName = "Shield";

        // It goes this deep into a body, or a little way out of the far side of what is thinner; but in by no less than that, metres.
        private const float Deepest = 0.14f, OutBehind = 0.025f, Shallowest = 0.045f;
        // The nearest place is the least far beside the flight, metres. A metre further on counts as this much further beside it, a place turned right away from it as that much, and one with nothing behind it to hold an arrow as this much.
        private const float Later = 0.15f, Slant = 0.03f, Loose = 0.06f;
        // So much of an arrow in a body holds it well; what it is through sooner than that is cloth, metres.
        private const float Firm = 0.05f, Cloth = 0.012f;
        // A place so far behind it is not in its way, metres; nor is one that faces it by less than this.
        private const float Behind = 0.5f, Facing = 0.2f;
        // It goes in where it first meets the skin: no further beside a place than this, and at least so much sooner. Cloth no further in front of the body than this does not hold it, metres.
        private const float On = 0.013f, Sooner = 0.03f, Flap = 0.2f;
        private const int Tries = 3;

        // It strikes a shield no nearer its edge than this share of the way out, goes through it by this much, and no deeper than that, metres.
        private const float WithinShield = 0.6f, Through = 0.01f, DeepestInShield = 0.14f;

        private static Matrix4x4[] _bones = new Matrix4x4[0];

        /// <summary>
        /// Where the point of an arrow that struck <paramref name="struck"/> at <paramref name="from"/>, flying
        /// <paramref name="along"/> (of length 1), comes to rest, and what carries it.
        /// </summary>
        public static void Find(BanditAI struck, Vector3 from, Vector3 along, out Vector3 point, out Transform holds)
        {
            holds = struck.transform;
            point = from + along * Deepest;
            if (!struck.TryGetComponent(out EnemyModel model) || !model.TrySkin(out BodySkin skin, out Transform[] bones)) return;
            if (_bones.Length < bones.Length) _bones = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++) _bones[i] = bones[i].localToWorldMatrix;

            float size = struck.transform.lossyScale.y;
            int place = Look(skin, bones, size, from, along, false, out Vector3 at, out float deep);
            if (place < 0) return;
            for (int i = 0; i < Tries; i++)
            {
                int sooner = Look(skin, bones, size, at, along, true, out Vector3 there, out float so);
                if (sooner < 0) break;
                place = sooner;
                at = there;
                deep = so;
            }
            point = at + along * Mathf.Clamp(deep + OutBehind, Shallowest, Deepest);
            holds = bones[skin.Pulls[skin.Places[place].Pull].Bone];
        }

        // The place of the skin a flight goes by nearest to; or, when it is to go through it, the first one that is sooner than "from". And how deep the body is there, the way it flies. -1 when there is none.
        private static int Look(BodySkin skin, Transform[] bones, float size, Vector3 from, Vector3 along, bool through, out Vector3 at, out float deep)
        {
            int found = -1;
            float least = through ? -Sooner : float.MaxValue;
            at = from;
            deep = 0f;
            for (int b = 0; b < skin.Parts.Length; b++)
            {
                BodySkin.Part part = skin.Parts[b];
                if (part.Count == 0) continue;
                Vector3 to = _bones[b].MultiplyPoint3x4(part.Middle) - from;
                float on = Vector3.Dot(to, along), reach = part.Reach * size, beside = (to - along * on).magnitude - reach;
                if (through ? beside > On || on - reach > least : beside > least || on + reach < -Behind) continue;
                Quaternion turn = bones[b].rotation;
                for (int i = part.First; i < part.First + part.Count; i++)
                {
                    float faces = -Vector3.Dot(turn * skin.Places[i].Out, along);
                    if (faces < Facing) continue;
                    Vector3 here = skin.Where(i, _bones);
                    to = here - from;
                    on = Vector3.Dot(to, along);
                    beside = (to - along * on).magnitude;
                    float body = skin.Places[i].Deep * size * faces, far = on;
                    if (through)
                    {
                        if (beside > On || (body < Cloth && on > -Flap)) continue;
                    }
                    else
                    {
                        if (on < -Behind) continue;
                        far = beside + Later * Mathf.Max(0f, on) + Slant * (1f - faces) + Loose * Mathf.Clamp01(1f - body / Firm);
                    }
                    if (far >= least) continue;
                    least = far;
                    found = i;
                    at = here;
                    deep = body;
                }
            }
            return found;
        }

        /// <summary>The same in the shield they caught it with. False when they show none.</summary>
        public static bool FindInShield(BanditAI struck, Vector3 from, Vector3 along, out Vector3 point, out Transform holds)
        {
            point = from;
            holds = null;
            foreach (MeshFilter board in struck.GetComponentsInChildren<MeshFilter>())
            {
                if (board.sharedMesh == null || !board.TryGetComponent(out Renderer shown) || !shown.enabled) continue;
                Transform shield = board.transform;
                while (shield != null && shield != struck.transform && shield.name != ShieldName) shield = shield.parent;
                if (shield == null || shield == struck.transform) continue;

                Transform t = board.transform;
                Bounds b = board.sharedMesh.bounds;
                Vector3 to = t.TransformPoint(b.center) - from;
                float s = Vector3.Dot(to, along);
                from += Over(to - along * s, WithinShield * Middle(Vector3.Scale(b.extents, t.lossyScale)));
                // Into the box round the shield and out of it again, looked at from in front and from behind; it is as thick as the shield is bent.
                const float outside = 3f;
                float far = t.InverseTransformVector(along).magnitude;
                var there = new Ray(t.InverseTransformPoint(from + along * (s - outside)), t.InverseTransformVector(along));
                var back = new Ray(t.InverseTransformPoint(from + along * (s + outside)), t.InverseTransformVector(-along));
                if (!b.IntersectRay(there, out float enters) || !b.IntersectRay(back, out float leaves)) continue;
                enters = s - outside + enters / far;
                leaves = s + outside - leaves / far;
                point = from + along * Mathf.Min(leaves + Through, enters + DeepestInShield);
                holds = shield;
                return true;
            }
            return false;
        }

        // How far an arrow that goes by at "beside" from a thing must be moved over to go by it at no more than "most".
        private static Vector3 Over(Vector3 beside, float most)
        {
            float off = beside.magnitude;
            return off > most ? beside * ((off - most) / off) : Vector3.zero;
        }

        private static float Middle(Vector3 v)
        {
            float x = Mathf.Abs(v.x), y = Mathf.Abs(v.y), z = Mathf.Abs(v.z);
            return x + y + z - Mathf.Max(x, Mathf.Max(y, z)) - Mathf.Min(x, Mathf.Min(y, z));
        }
    }
}
