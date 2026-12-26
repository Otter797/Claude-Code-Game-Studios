using Gravelight.Enemies;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>
    /// A snare that has caught someone: its jaws snap up round their nearest leg and hold it until they are free. It is only
    /// something to see; <see cref="SnareTrap"/> does the holding.
    /// </summary>
    public sealed class SprungSnare : MonoBehaviour
    {
        /// <summary>The names of the parts of a trap that move: the two half rings, the springs at either end and the catch that holds them open.</summary>
        public const string JawFront = "JawFront", JawBack = "JawBack", SpringLeft = "SpringLeft", SpringRight = "SpringRight", Catch = "Catch";

        // How long it takes to shut, seconds; how far the jaws turn up, the springs after them, and the catch, which is thrown right over, degrees.
        private const float ShutSeconds = 0.07f, Jaws = 76f, Springs = 15.6f, Thrown = 179f;
        // How fast the leg it holds can drag it over the floor, metres a second.
        private const float Dragged = 2.5f;
        // An ankle on the floor is no higher than this, and the shin over it no shorter, metres.
        private const float AnkleHigh = 0.3f, Shin = 0.2f;

        private Transform _model, _leg;
        private Vector3 _from;
        private float _age, _seconds;
        private bool _shut;

        /// <summary>Shuts the set trap <paramref name="model"/> on <paramref name="caught"/>, for <paramref name="seconds"/>. It takes the model over.</summary>
        public static SprungSnare Shut(Transform model, BanditAI caught, float seconds)
        {
            var sprung = new GameObject("SprungSnare").AddComponent<SprungSnare>();
            sprung._from = model.position;
            sprung._leg = Leg(caught, model.position);
            sprung._seconds = seconds;
            sprung.transform.position = model.position;
            model.SetParent(sprung.transform, true);
            sprung._model = model;
            return sprung;
        }

        /// <summary>Turns the parts of the trap <paramref name="model"/> to how they stand when it is <paramref name="shut"/>: 0 lies open, 1 is shut.</summary>
        public static void Pose(Transform model, float shut)
        {
            foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
            {
                Vector3 turned;
                switch (part.name)
                {
                    case JawFront: turned = Vector3.left * Jaws; break;
                    case JawBack: turned = Vector3.right * Jaws; break;
                    case SpringLeft: turned = Vector3.forward * Springs; break;
                    case SpringRight: turned = Vector3.back * Springs; break;
                    case Catch: turned = Vector3.right * Thrown; break;
                    default: continue;
                }
                part.localRotation = Quaternion.Euler(turned * shut);
            }
        }

        // The ankle of their leg that is nearest to the trap: the end, near the floor, of a long bone. The models' bones have no names in
        // common. Someone without a skeleton is held where they stand.
        private static Transform Leg(BanditAI caught, Vector3 trap)
        {
            Transform best = caught.transform;
            float nearest = float.MaxValue;
            foreach (SkinnedMeshRenderer skin in caught.GetComponentsInChildren<SkinnedMeshRenderer>())
                foreach (Transform bone in skin.bones)
                {
                    if (bone == null || bone.parent == null || bone.position.y - trap.y > AnkleHigh) continue;
                    if ((bone.position - bone.parent.position).sqrMagnitude < Shin * Shin || bone.parent.position.y < bone.position.y) continue;
                    float off = Vector3.ProjectOnPlane(bone.position - trap, Vector3.up).sqrMagnitude;
                    if (off >= nearest) continue;
                    nearest = off;
                    best = bone;
                }
            return best;
        }

        // After the body has taken its pose for this frame. Someone who is caught mid-stride still brings that foot to where they
        // stand, and the trap goes along the floor with it.
        private void LateUpdate()
        {
            _age += Time.deltaTime;
            if (_age >= _seconds)
            {
                Destroy(gameObject);
                return;
            }
            if (_model == null) return;
            float shut = Mathf.Clamp01(_age / ShutSeconds);
            Vector3 leg = _leg != null ? new Vector3(_leg.position.x, _from.y, _leg.position.z) : transform.position;
            transform.position = _shut ? Vector3.MoveTowards(transform.position, leg, Dragged * Time.deltaTime) : Vector3.Lerp(_from, leg, shut);
            if (_shut) return;
            Pose(_model, shut * shut);
            _shut = shut >= 1f;
        }
    }
}
