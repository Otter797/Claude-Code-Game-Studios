using System;
using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Game;
using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>
    /// The trap on a coffer as one sees it: its cords, the slow match on the coffer's ledge that burns to a pot of powder, the cover that
    /// falls on the pot, and the coffer's lid. It knows no rules: <see cref="WireTrapGame"/> tells it what happens to it. Put on when a raid
    /// begins, see <see cref="Fit"/>. Its cords are counted as they are seen, from the left.
    /// </summary>
    public sealed class TrapRig : MonoBehaviour
    {
        /// <summary>The names of the match's parts: the match itself, and the cover of the pot, which lies at its hinge.</summary>
        public const string MatchPart = "Match", CoverPart = "Cover";
        /// <summary>How far the cover is turned when it lies on the match's end, degrees.</summary>
        public const float CoverShut = 8f;

        // Seconds: the cover falls shut; then the lid waits so long and takes so long to go up. It comes to rest with a small bounce, degrees.
        private const float CoverFalls = 0.12f, LidWaits = 0.42f, LidTakes = 0.72f, LidBounce = 3f;
        /// <summary>Seconds from when it is drawn until the lid begins to rise.</summary>
        internal const float LidAfter = CoverFalls + LidWaits;
        // The bang: how wide the fire is, metres, the light it throws, candela, how far it comes to meet the eye, metres (less than the flash,
        // whose glow lies over its edge), and when it fades, seconds: later its picture is a black cloud.
        // Powder leaves a grey one: how many puffs, how wide each gets, metres, how long it stays, seconds, how fast it goes, metres a second, and how much it hides.
        private const float FireWide = 1.5f, FireCandela = 260f, FireDeep = 0.35f, FireFades = 0.07f, FireGone = 0.26f, SmokeWide = 1.25f, SmokeStays = 3.4f, SmokeFast = 0.8f, SmokeCover = 0.85f;
        private const int SmokePuffs = 10;
        private static readonly Color Fire = new Color(1f, 0.58f, 0.24f);

        private readonly List<BentCord> _cords = new List<BentCord>();
        private Transform _lid, _cover;
        private GameObject _fuse;
        private SlowMatch _match;
        private Quaternion _coverUp;
        private Flipbook _fire;
        private float _since, _rushes, _rushFrom, _burning;

        /// <summary>How many cords it has.</summary>
        public int Cords => _cords.Count;
        /// <summary>The candle that stands before the coffer, or null.</summary>
        public Transform Candle { get; private set; }
        /// <summary>Someone is working on it.</summary>
        public bool Worked { get; internal set; }
        /// <summary>It is drawn: the cover has fallen, and the lid goes up.</summary>
        public bool Safe { get; private set; }
        /// <summary>The lid of a drawn trap is all the way up.</summary>
        public bool LidUp { get; private set; }

        /// <summary>Puts the match and the powder on a coffer and takes hold of its cords. Null when it has none that can be moved.</summary>
        /// <param name="coffer">What the coffer's model and its cords are under; its front is +Z.</param>
        internal static TrapRig Fit(Transform coffer, LootConfig config, Transform candle)
        {
            if (coffer.TryGetComponent(out TrapRig before)) return before;
            var cords = new List<Transform>();
            foreach (Transform tied in coffer)
                if (tied.name.StartsWith(LootInteractable.CordName, StringComparison.Ordinal) && tied.Find("Cord") is Transform cord && cord != null) cords.Add(cord);
            if (cords.Count == 0) return null;
            cords.Sort((a, b) => b.parent.localPosition.x.CompareTo(a.parent.localPosition.x));   // who stands before it has +X on the left
            var rig = coffer.gameObject.AddComponent<TrapRig>();
            foreach (Transform cord in cords) rig._cords.Add(new BentCord(cord));
            rig._lid = LootInteractable.PartOf(coffer, LootInteractable.LidName);
            rig.Candle = candle;
            if (config.TrapMatchModel == null) return rig;
            rig._fuse = Instantiate(config.TrapMatchModel, coffer);
            rig._fuse.name = "TrapMatch";
            rig._match = SlowMatch.Of(rig._fuse.transform.Find(MatchPart).gameObject);
            rig._cover = rig._fuse.transform.Find(CoverPart);
            if (rig._cover != null) rig._coverUp = rig._cover.localRotation;
            return rig;
        }

        /// <summary>The middle of a cord where nobody has touched it, in the frame of the coffer.</summary>
        public Vector3 CordAt(int cord) => transform.InverseTransformPoint(_cords[cord].Place.position);

        /// <summary>How far a cord is drawn off its line now, metres.</summary>
        public Vector3 CordOff(int cord) => _cords[cord].Off;

        /// <summary>Where the match burns, in the world.</summary>
        public Vector3 MatchEnd => _match != null ? _match.End : transform.position;

        /// <summary>All as it is when nobody has touched it: tight cords and a whole match.</summary>
        internal void Set()
        {
            foreach (BentCord cord in _cords) cord.Straighten();
            if (_match != null) _match.Burn(0f);
        }

        internal void Kindle()
        {
            if (_match != null) _match.Kindle();
        }

        internal void Burn(float share)
        {
            if (_match == null || _rushes > 0f) return;
            _match.Burn(share);
            _match.Fierce = share > 0.7f ? 1.8f : 1f;   // it is nearly there
        }

        internal void Hold(int cord, Vector3 off, float at) => _cords[cord].Hold(off, at);

        internal void LetGo(int cord, bool slack) => _cords[cord].LetGo(slack);

        // Its lower piece falls to the side of the hand (-X), but that of the last cord would end in the coffer's corner post there.
        internal void Cut(int cord, float at) => _cords[cord].Part(at, cord == _cords.Count - 1 ? 1f : -1f);

        /// <summary>The fire runs along what is left of the match.</summary>
        internal void Rush(float seconds)
        {
            if (_match == null) return;
            (_rushes, _rushFrom) = (1f / Mathf.Max(0.01f, seconds), _match.Burnt);
            _match.Fierce = 3f;
        }

        /// <summary>It is drawn: the cover falls on the powder, the match goes out, and the lid goes up.</summary>
        internal void Disarm()
        {
            if (Safe) return;
            (Safe, _since) = (true, 0f);
            if (_match != null) _match.PutOut();
        }

        /// <summary>It is drawn, and has been for a while.</summary>
        internal void Settle()
        {
            Disarm();
            _since = LidAfter + LidTakes;
            Rise();
        }

        /// <summary>Nobody works on it any more; the match has gone out.</summary>
        internal void Quench()
        {
            foreach (BentCord cord in _cords) cord.LetGo(false);
            if (_match != null) _match.PutOut();
        }

        /// <summary>Nothing of the match and the powder is left. That of a drawn trap stays.</summary>
        internal void Spend()
        {
            if (!Safe && _fuse != null) _fuse.SetActive(false);
        }

        /// <summary>The powder goes off.</summary>
        internal void Burst()
        {
            Vector3 at = _cover != null ? _cover.position : transform.TransformPoint(new Vector3(0f, 0.5f, 0.3f)), outward = transform.forward;
            Spend();
            FxLibrary fx = FxLibrary.Instance;
            if (fx == null) return;
            SpellGlow.Flash(at, Fire, FireWide * 0.8f, 0.3f, outward);
            SpellGlow.Gleam(at + outward * 0.5f, Fire, FireCandela, 0.45f);
            if (fx.Explosion != null)
            {
                var holder = new GameObject("TrapBang").transform;
                holder.position = at + outward * 0.12f;
                (_fire, _burning) = (Flipbook.Make(holder, fx.Explosion, fx.ExplosionColumns, fx.ExplosionRows, FireWide, fx.ExplosionFramesPerSecond, false), 0f);
                _fire.Fill(FireDeep, Enemies.BloodFx.FloorUnder(holder.position));
                Destroy(holder.gameObject, FireGone + 0.1f);
            }
            for (int i = 0; i < SmokePuffs; i++)
            {
                Vector3 way = UnityEngine.Random.insideUnitSphere, drift = transform.right * way.x + Vector3.up * (0.35f + 0.65f * Mathf.Abs(way.y)) + outward * (0.6f * Mathf.Abs(way.z));
                SmokePuff.Blow(at + outward * 0.1f + drift * 0.12f, drift * SmokeFast, SmokeWide * UnityEngine.Random.Range(0.7f, 1.15f), SmokeStays * UnityEngine.Random.Range(0.55f, 1f), SmokeCover * UnityEngine.Random.Range(0.6f, 1f));
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            foreach (BentCord cord in _cords) cord.Tick(dt);
            if (_fire != null) _fire.SetTint(new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FireFades, FireGone, _burning += dt))));
            if (_rushes > 0f && _match != null && _match.Lit) _match.Burn(Mathf.MoveTowards(_match.Burnt, 1f, (1f - _rushFrom) * _rushes * dt));
            if (!Safe || LidUp) return;
            _since += dt;
            Rise();
        }

        private void Rise()
        {
            if (_cover != null) _cover.localRotation = Quaternion.Slerp(_coverUp, Quaternion.Euler(0f, 0f, CoverShut), Mathf.Pow(Mathf.Clamp01(_since / CoverFalls), 2f));
            float up = Mathf.Clamp01((_since - LidAfter) / LidTakes);
            if (_lid != null) _lid.localRotation = Quaternion.Euler(-LootInteractable.LidTurn * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(up * 1.35f)) + LidBounce * Mathf.Sin(Mathf.Clamp01((up - 0.74f) / 0.26f) * Mathf.PI), 0f, 0f);
            LidUp = up >= 1f;
        }

        private void OnDestroy()
        {
            foreach (BentCord cord in _cords) cord.Release();
        }
    }
}
