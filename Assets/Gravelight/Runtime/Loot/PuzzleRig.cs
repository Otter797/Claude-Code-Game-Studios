using System;
using Gravelight.Config;
using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>
    /// The puzzle box as one sees it: a round box whose lid is three rings about a stone, each with six signs on it, that turn under a mark on its
    /// far side. It knows no rules: <see cref="PuzzleBoxGame"/> tells it how far each ring is turned. The lid is put on in place of the plain one
    /// when a raid begins, see <see cref="Fit"/>. What is said here of places on it is in the frame of who stands before it, with 0 in the middle
    /// of the box where the lid lies on it: X to their right, Y up, Z away from them.
    /// </summary>
    public sealed class PuzzleRig : MonoBehaviour
    {
        /// <summary>How many rings there are, from the outer one in, and how many signs each has.</summary>
        public const int Rings = 3, Signs = 6;
        /// <summary>From one sign to the next, degrees.</summary>
        public const float Step = 360f / Signs;
        /// <summary>The names of the parts of the lid that turn begin so; the outer ring is number 1.</summary>
        public const string RingName = "Ring";
        /// <summary>The name of the part of its hinge that stays on the box when the lid opens.</summary>
        public const string LeafName = "Leaf";
        /// <summary>What each ring is like, metres: how far out it begins and ends, and how high it is there.</summary>
        public static readonly (float outer, float inner, float low, float high)[] Faces =
        {
            (0.0708f, 0.0532f, 0.0085f, 0.0105f), (0.0528f, 0.0352f, 0.0135f, 0.0155f), (0.0348f, 0.0172f, 0.0185f, 0.0205f),
        };
        /// <summary>What the lid turns about when it opens.</summary>
        public static readonly Vector3 Hinge = new Vector3(0f, -0.002f, 0.08f);

        // How far it opens, degrees; and how a sun gleams.
        private const float Opens = 108f, Gleams = 2.4f;
        private static readonly Color GleamColor = new Color(1f, 0.66f, 0.24f);
        private static readonly int GlowId = Shader.PropertyToID("_EmissiveColor");

        private readonly Transform[] _rings = new Transform[Rings];
        private readonly Renderer[] _faces = new Renderer[Rings];
        private readonly float[] _turned = new float[Rings], _gleams = new float[Rings];
        private readonly int[] _values = new int[Rings];
        private Transform _frame, _lid;
        private GameObject _gold;
        private MaterialPropertyBlock _shows;

        /// <summary>Someone is at work on it.</summary>
        public bool Worked { get; internal set; }
        /// <summary>How far its lid is open: 0 = shut, 1 = as far as it goes.</summary>
        public float Opened { get; private set; }
        /// <summary>The middle of the box, turned like who stands before it.</summary>
        public Transform Frame => _frame;
        /// <summary>A candle that stands about there, or null.</summary>
        public Transform Candle { get; private set; }
        /// <summary>Which sign of each ring is at the mark, as it was left: 0 is the sun.</summary>
        public int[] Values => (int[])_values.Clone();

        /// <summary>Puts the lid with the rings on the box under <paramref name="visual"/>. Returns null when that has none, or when there is no such lid.</summary>
        public static PuzzleRig Fit(Transform visual, LootConfig config, Transform candle)
        {
            if (visual.TryGetComponent(out PuzzleRig before)) return before;
            Transform bowl = LootInteractable.PartOf(visual, LootInteractable.BowlName), lid = LootInteractable.PartOf(visual, LootInteractable.LidName);
            if (bowl == null || lid == null || config.PuzzleRingsModel == null) return null;
            var rig = visual.gameObject.AddComponent<PuzzleRig>();
            (rig._shows, rig.Candle) = (new MaterialPropertyBlock(), candle);
            Bounds box = bowl.GetComponent<Renderer>().bounds;
            rig._frame = new GameObject("PuzzleFrame").transform;
            rig._frame.SetParent(visual, false);
            rig._frame.SetPositionAndRotation(new Vector3(box.center.x, box.max.y, box.center.z), Quaternion.LookRotation(-visual.forward, Vector3.up));   // who opens it stands before its front
            Renderer plain = lid.GetComponent<Renderer>();
            plain.enabled = false;
            rig._lid = rig.PutIn(config.PuzzleRingsModel, plain.renderingLayerMask);
            for (int i = 0; i < Rings; i++)
            {
                rig._rings[i] = rig._lid.Find(RingName + (i + 1));
                rig._faces[i] = rig._rings[i].GetComponent<Renderer>();
            }
            Transform leaf = rig._lid.Find(LeafName);
            if (leaf != null) leaf.SetParent(rig._frame, true);
            if (config.PuzzleGoldModel != null) rig._gold = rig.PutIn(config.PuzzleGoldModel, plain.renderingLayerMask).gameObject;
            return rig;
        }

        private Transform PutIn(GameObject model, uint lit)
        {
            Transform thing = Instantiate(model, _frame, false).transform;
            thing.name = model.name;
            foreach (Renderer r in thing.GetComponentsInChildren<Renderer>()) r.renderingLayerMask = lit;
            return thing;
        }

        /// <summary>Turns every ring so that this sign of it is at the mark.</summary>
        public void Show(int[] values)
        {
            Array.Copy(values, _values, Rings);
            for (int i = 0; i < Rings; i++) Turn(i, _values[i] * Step);
        }

        /// <summary>Turns a ring: so many degrees, as the hands of a clock go, since its sun was at the mark.</summary>
        internal void Turn(int ring, float turned)
        {
            _turned[ring] = turned;
            _rings[ring].localRotation = Quaternion.AngleAxis(turned, Vector3.up);
        }

        /// <summary>How far a ring is turned, degrees.</summary>
        public float Turned(int ring) => _turned[ring];

        /// <summary>Lets the sun of a ring gleam by a share.</summary>
        internal void Gleam(int ring, float share)
        {
            if (Mathf.Approximately(share, _gleams[ring])) return;
            _gleams[ring] = share;
            _faces[ring].GetPropertyBlock(_shows);
            _shows.SetColor(GlowId, GleamColor * (Gleams * share));
            _faces[ring].SetPropertyBlock(_shows);
        }

        /// <summary>Opens its lid by a share of its way. It may go a little further than it stays.</summary>
        internal void Open(float share)
        {
            Opened = share;
            Quaternion turned = Quaternion.AngleAxis(Opens * share, Vector3.right);
            _lid.SetLocalPositionAndRotation(Hinge - turned * Hinge, turned);
        }

        /// <summary>A place on a ring, in the middle of its breadth, so many degrees from the mark as the hands of a clock go: in its frame.</summary>
        public static Vector3 On(int ring, float angle) => At(angle, (Faces[ring].outer + Faces[ring].inner) * 0.5f);

        /// <summary>A place on the rings, so many degrees from the mark and so far from the middle: in its frame.</summary>
        public static Vector3 At(float angle, float far)
        {
            (float outer, float inner, float low, float high) = Faces[RingAt(far)];
            return Quaternion.AngleAxis(angle, Vector3.up) * new Vector3(0f, Mathf.Lerp(low, high, Mathf.InverseLerp(outer, inner, far)), far);
        }

        /// <summary>The ring that is so far from the middle.</summary>
        public static int RingAt(float far)
        {
            int ring = 0;
            while (ring + 1 < Rings && far < (Faces[ring].inner + Faces[ring + 1].outer) * 0.5f) ring++;
            return ring;
        }

        /// <summary>Nobody turns it any more. It stays as it was left.</summary>
        internal void Rest(int[] values)
        {
            Worked = false;
            Show(values);
            for (int i = 0; i < Rings; i++) Gleam(i, 0f);
        }

        /// <summary>It is open, and what was in it is gone.</summary>
        internal void Settle()
        {
            Rest(new int[Rings]);
            Open(1f);
            if (_gold != null) _gold.SetActive(false);   // it is in their pack now
        }
    }
}
