using System.Collections.Generic;
using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>
    /// A cord held by a staple near each end, whose points can be moved: drawn aside at one place, let go so that it shivers or hangs
    /// slack, or cut in two. In the frame of the cord its middle is at 0, it runs along Y, and it lies on the wood with its front to +Z.
    /// Until it is first touched it shows the shape that all cords share.
    /// </summary>
    internal sealed class BentCord
    {
        // From its middle to a staple, metres: only what is between the staples moves.
        private const float Free = 0.11f;
        // A tight cord: how fast it shivers, for each second, how far at least, metres, and in how many seconds a third of it is left.
        private const float Shivers = 15f, ShiversBy = 0.0045f, ShiverDies = 0.17f;
        // A slack one: the same for how it swings, and how far it hangs off its line ever after.
        private const float Swings = 2.7f, SwingDies = 0.28f, HangsBy = 0.014f;
        private const float StillAfter = 1.8f;
        // Cut: how fast its pieces fall and swing, and how far round each stretch of the lower one goes, degrees, from its staple to its end.
        private const float FallDies = 0.13f, FallSwings = 2.4f, UpperCurl = 16f, UpperSwing = 34f;
        private static readonly float[] LowerCurl = { 0f, 34f, 74f, 98f, 108f, 118f, 138f, 166f };
        // The end that is cut is squeezed to this share of its thickness; it is cut no nearer to a staple than this, metres.
        private const float Squeezed = 0.3f, OffStaple = 0.035f;
        private const int Stretches = 14;

        private enum How { Still, Held, Free, Cut }

        private readonly MeshFilter _shown;
        private readonly Mesh _shared;
        private Mesh _own;
        private Vector3[] _straight, _facing, _points, _faces;
        private How _how;
        private Vector3 _from, _hangs, _falls;
        private float _at, _since;
        private bool _slack;
        private readonly Vector3[] _line = new Vector3[Stretches + 1];
        private readonly float[] _turned = new float[Stretches + 1];

        /// <summary>The cord that <paramref name="part"/> shows.</summary>
        internal BentCord(Transform part)
        {
            Place = part;
            _shown = part.GetComponent<MeshFilter>();
            _shared = _shown.sharedMesh;
        }

        internal Transform Place { get; }
        /// <summary>How far its most bent place now is from where it lay, metres.</summary>
        internal Vector3 Off { get; private set; }

        /// <summary>As it was before anyone touched it.</summary>
        internal void Straighten()
        {
            _how = How.Still;
            Off = Vector3.zero;
            _shown.sharedMesh = _shared;
            Release();
        }

        /// <summary>Something has hold of it <paramref name="at"/> so far over its middle, and has drawn it <paramref name="off"/> from its line.</summary>
        internal void Hold(Vector3 off, float at)
        {
            if (_how == How.Cut) return;
            Take();
            (_how, Off, _at) = (How.Held, off, Mathf.Clamp(at, -Free + OffStaple, Free - OffStaple));
            Lay(0.35f);
        }

        /// <summary>Lets go of it.</summary>
        internal void LetGo(bool slack)
        {
            if (_how != How.Held) return;
            (_how, _since, _slack, _from) = (How.Free, 0f, slack, Off);
            Vector3 way = Off.sqrMagnitude > 1e-8f ? Off.normalized : Vector3.left;
            if (!slack) _from = way * Mathf.Max(Off.magnitude, ShiversBy);
            _hangs = slack ? new Vector3(way.x, 0f, 0.25f).normalized * HangsBy : Vector3.zero;
        }

        /// <summary>Cuts it <paramref name="at"/> so far over its middle.</summary>
        /// <param name="side">Which way its lower piece falls: 1 = to +X, -1 = to -X.</param>
        internal void Part(float at, float side)
        {
            if (_how == How.Cut) return;
            Take();
            (_how, _since, _at) = (How.Cut, 0f, Mathf.Clamp(at, -Free + OffStaple, Free - OffStaple));
            _falls = new Vector3(0.62f * side, 0f, 0.78f);
            // No face goes on from one piece to the other, and both ends are squeezed.
            int[] corners = _own.triangles;
            var kept = new List<int>(corners.Length);
            var ends = new HashSet<int>();
            for (int t = 0; t < corners.Length; t += 3)
            {
                int over = 0;
                for (int k = 0; k < 3; k++) if (_straight[corners[t + k]].y > _at) over++;
                for (int k = 0; k < 3; k++)
                    if (over == 0 || over == 3) kept.Add(corners[t + k]);
                    else ends.Add(corners[t + k]);
            }
            foreach (int i in ends) _straight[i] = new Vector3(_straight[i].x * Squeezed, _straight[i].y, _straight[i].z * Squeezed);
            _own.SetTriangles(kept, 0);
            LayPieces();
        }

        internal void Tick(float dt)
        {
            if (_how == How.Still || _how == How.Held || _since > StillAfter) return;
            _since += dt;
            if (_how == How.Cut)
            {
                LayPieces();
                return;
            }
            float dies = Mathf.Exp(-_since / (_slack ? SwingDies : ShiverDies)), beat = Mathf.Cos(2f * Mathf.PI * (_slack ? Swings : Shivers) * _since);
            Off = _since > StillAfter ? _hangs : _hangs + (_from - _hangs) * (dies * beat);
            Lay(1f);
        }

        internal void Release()
        {
            if (_own != null) Object.Destroy(_own);
            _own = null;
        }

        // Its own copy of the shape, to be moved about.
        private void Take()
        {
            if (_own != null) return;
            _own = Object.Instantiate(_shared);
            _own.MarkDynamic();
            _straight = _own.vertices;
            _facing = _own.normals;
            _points = new Vector3[_straight.Length];
            _faces = new Vector3[_straight.Length];
            _shown.sharedMesh = _own;
        }

        // Drawn aside at one place: 0 = in two straight stretches, as a tight string, 1 = in one bow.
        private void Lay(float round)
        {
            float peak = _how == How.Held ? _at : 0f;
            for (int i = 0; i < _straight.Length; i++)
            {
                float y = _straight[i].y, share = Mathf.Clamp01(y <= peak ? (y + Free) / (peak + Free) : (Free - y) / (Free - peak));
                _points[i] = _straight[i] + Off * Mathf.Lerp(share, Mathf.Sin(share * Mathf.PI * 0.5f), round);
            }
            _own.SetVertices(_points);
            _own.RecalculateBounds();
        }

        // The upper piece hangs from its staple and swings; the lower one falls over and hangs down.
        private void LayPieces()
        {
            float swing = Mathf.Exp(-_since / SwingDies) * Mathf.Cos(2f * Mathf.PI * FallSwings * _since);
            float fallen = 1f - Mathf.Exp(-_since / FallDies) * Mathf.Cos(2f * Mathf.PI * FallSwings * 0.6f * _since);
            foreach (bool upper in new[] { true, false })
            {
                Vector3 on = upper ? Vector3.down : Vector3.up, axis = Vector3.Cross(on, _falls).normalized;
                float length = upper ? Free - _at : _at + Free, step = length / Stretches;
                _line[0] = Vector3.up * (upper ? Free : -Free);
                for (int s = 0; s <= Stretches; s++)
                {
                    float share = s / (float)Stretches, on2 = share * (LowerCurl.Length - 1);
                    int low = Mathf.Min((int)on2, LowerCurl.Length - 2);
                    _turned[s] = upper ? share * (UpperCurl * fallen + UpperSwing * swing * (1f - Mathf.Exp(-_since / 0.03f))) : Mathf.Lerp(LowerCurl[low], LowerCurl[low + 1], on2 - low) * fallen;
                    if (s > 0) _line[s] = _line[s - 1] + Quaternion.AngleAxis((_turned[s] + _turned[s - 1]) * 0.5f, axis) * on * step;
                }
                for (int i = 0; i < _straight.Length; i++)
                {
                    Vector3 p = _straight[i];
                    if (p.y > _at != upper) continue;
                    float from = upper ? Free - p.y : p.y + Free;
                    if (from <= 0f)
                    {
                        (_points[i], _faces[i]) = (p, _facing[i]);   // the knot beyond the staple
                        continue;
                    }
                    float place = Mathf.Min(from / step, Stretches - 0.001f);
                    int k = (int)place;
                    Quaternion turn = Quaternion.AngleAxis(Mathf.Lerp(_turned[k], _turned[k + 1], place - k), axis);
                    _points[i] = Vector3.Lerp(_line[k], _line[k + 1], place - k) + turn * new Vector3(p.x, 0f, p.z);
                    _faces[i] = turn * _facing[i];
                }
            }
            _own.SetVertices(_points);
            _own.SetNormals(_faces);
            _own.RecalculateBounds();
        }
    }
}
