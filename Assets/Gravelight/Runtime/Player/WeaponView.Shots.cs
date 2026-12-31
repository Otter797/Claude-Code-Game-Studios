using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Game;
using UnityEngine;

namespace Gravelight.Player
{
    // What is shot or thrown: the string that is drawn, the arrow on it, the hand that fetches the next one, the reloading of a
    // crossbow, and the flick of a knife or a wand. When something is loosed, and how soon the next can be, is up to RangedAttack.
    public sealed partial class WeaponView
    {
        /// <summary>The shape of a weapon's mesh with its string drawn all the way.</summary>
        public const string DrawnShape = "Drawn";

        // How soon the next arrow is on the string, each second: at leisure, and when the string is wanted already.
        private const float Fetches = 1.2f, Hurries = 2.7f;
        // The part of that in which the hand is at the quiver, and from when it is back on the string.
        private const float AtQuiver = 0.46f, OnString = 0.86f;
        // Through a reload: the string is drawn, the hand has a bolt, the bolt lies in its groove, the hand is back.
        private const float DrawFrom = 0.3f, DrawTo = 0.52f, HasBolt = 0.67f, Laid = 0.83f, Back = 0.97f;
        // Seconds after a throw: the knife leaves the hand, the arm has followed through, the hand is out of sight, it is back with another.
        private const float Leaves = 0.045f, Follows = 0.15f, Gone = 0.32f, Returned = 0.62f;

        private readonly List<(SkinnedMeshRenderer skin, int shape)> _strings = new List<(SkinnedMeshRenderer, int)>();
        private readonly List<(float at, Placed hand)> _keys = new List<(float, Placed)>();
        private Transform _shot;            // the arrow on the string, the bolt in its groove
        private float _shotLength;
        private float _sinceShot = 99f, _aims, _string, _fetched = 1f;
        private HeldPose _loosedAt;         // where the weapon was, and the hand
        private Placed _handAt;
        private bool _emptyHand;            // the knife is thrown and there is no other in the hand yet

        /// <summary>From where what is shot is seen to leave: right of the eyes and above them, metres.</summary>
        public Vector2 ShotFrom
        {
            get
            {
                if (_view == null || _camera == null) return Vector2.zero;
                return _camera.InverseTransformPoint(_shot != null ? _shot.position : _view.position);
            }
        }

        private bool Strung => _hold.Pull != Vector3.zero;

        /// <summary>A hand in the camera's frame, whatever it holds: z is where its knuckles face, y the side of its thumb.</summary>
        private readonly struct Placed
        {
            public readonly Vector3 At;
            public readonly Quaternion Turn;
            public readonly float Open, Play;

            public Placed(Vector3 at, Quaternion turn, float open, float play = UsualPlay)
            {
                At = at;
                Turn = turn;
                Open = open;
                Play = play;
            }

            public Placed Opened(float open) => new Placed(At, Turn, open, Play);
            public Placed To(Placed other, float share) =>
                new Placed(Vector3.Lerp(At, other.At, share), Quaternion.Slerp(Turn, other.Turn, share), Mathf.Lerp(Open, other.Open, share), Mathf.Lerp(Play, other.Play, share));
        }

        private void Load(BowConfig shoots)
        {
            _strings.Clear();
            (_sinceShot, _aims, _fetched, _emptyHand) = (99f, 0f, 1f, false);
            foreach (SkinnedMeshRenderer skin in _view.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                int shape = skin.sharedMesh != null ? skin.sharedMesh.GetBlendShapeIndex(DrawnShape) : -1;
                if (shape >= 0) _strings.Add((skin, shape));
            }
            _string = shoots != null && shoots.ReloadTime > 0f ? 1f : 0f;   // a crossbow is carried ready
            if (!Strung || shoots == null || shoots.ProjectileModel == null) return;
            _shot = new GameObject("Shot").transform;
            _shot.SetParent(_view, false);
            GameObject model = Instantiate(shoots.ProjectileModel, _shot);
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Bounds box = ModelFit.LocalBounds(_shot, model);
            _shotLength = _hold.ShotLength > 0f ? _hold.ShotLength : shoots.ProjectileLength;
            if (box.size.z <= 0f) return;
            float fit = _shotLength / box.size.z;
            model.transform.localScale *= fit;
            model.transform.localPosition = -box.center * fit;
        }

        private void Loosed(ArrowProjectile shot)
        {
            _head.Push(new Vector3(-_config.ShotJolt, 0f, 0f));
            _jolt.Push(Strung && _ranged.Config.Mode != RangedMode.Draw ? new Vector3(0f, 0.012f, -0.045f) : new Vector3(0f, 0f, 0.012f));
            _loosedAt = new HeldPose(_view.localPosition, _view.localRotation);
            if (Strung) _handAt = On(_view, OnTheString());
            (_sinceShot, _fetched) = (0f, 0f);
        }

        private static float Ramp(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));

        // Up and down again: at its highest after a fifth of the time.
        private static float Flick(float t, float seconds) => t >= seconds ? 0f : t < seconds * 0.2f ? Mathf.Sin(t / (seconds * 0.2f) * Mathf.PI * 0.5f) : 1f - Mathf.SmoothStep(0f, 1f, (t - seconds * 0.2f) / (seconds * 0.8f));

        private void ShowRanged(float dt)
        {
            BowConfig shoots = _ranged != null ? _ranged.Config : null;
            _sinceShot += dt;
            HeldPose now;
            if (shoots == null) now = Home;
            else if (Strung && shoots.Mode == RangedMode.Draw) now = Bow(dt);
            else if (Strung) now = Crossbow(dt);
            else if (shoots.Mode == RangedMode.Thrown) now = Thrown();
            else
            {
                // A wand is flicked at what it is aimed at, an orb is pushed towards it.
                bool orb = _hold.Right.Hovers > 0f;
                float by = Flick(_sinceShot, orb ? 0.7f : 0.36f);
                HeldPose home = Home;
                now = new HeldPose(home.Fist + (orb ? new Vector3(-0.05f, 0.035f, 0.13f) : new Vector3(-0.05f, 0.01f, 0.07f)) * by, Quaternion.AngleAxis(orb ? 0f : 42f * by, Vector3.right) * home.Turn);
            }
            _view.SetLocalPositionAndRotation(now.Fist, now.Turn);
            foreach ((SkinnedMeshRenderer skin, int shape) in _strings) if (skin != null) skin.SetBlendShapeWeight(shape, 100f * Mathf.Clamp01(_string));
        }

        private void Aim(bool raised, float dt) => _aims = Mathf.MoveTowards(_aims, raised ? 1f : 0f, dt / (raised ? 0.2f : 0.4f));

        private bool More => _ranged.AmmoCount == null || _ranged.AmmoCount() > 0;

        // A string that was let go sings for a moment.
        private float Sings => 0.09f * Mathf.Abs(Mathf.Cos(_sinceShot * 75f)) * Mathf.Exp(-_sinceShot * 20f);

        private HeldPose Bow(float dt)
        {
            bool drawing = _ranged.IsDrawing;
            Aim(drawing || _ranged.IsAiming || _sinceShot < 0.3f, dt);
            if (More || _fetched >= AtQuiver) _fetched = Mathf.Min(1f, _fetched + dt * (drawing ? Hurries : Fetches));
            else _fetched = Mathf.Min(AtQuiver, _fetched + dt * Fetches);   // there is none: the hand stays away
            if (drawing) _string = Mathf.MoveTowards(_string, _ranged.Draw * Ramp(OnString, 1f, _fetched), dt * 5f);
            else _string = _sinceShot < 0.4f ? Sings : Mathf.MoveTowards(_string, 0f, dt * 3f);

            HeldPose at = Moved(_rest.To(_guard, Mathf.SmoothStep(0f, 1f, _aims)), 1f);
            // It takes strength to hold it drawn, and it tips forward when it is let go.
            Vector3 shakes = new Vector3(Mathf.Sin(_time * 31f), Mathf.Sin(_time * 37f + 1f), 0f) * (0.0007f * Ramp(0.8f, 1f, _string));
            float tips = Flick(_sinceShot, 0.5f) * 9f;
            return new HeldPose(at.Fist + shakes, Quaternion.AngleAxis(tips, Vector3.right) * at.Turn);
        }

        private HeldPose Crossbow(float dt)
        {
            bool loading = _ranged.IsReloading;
            float done = _ranged.Reload;
            Aim(_ranged.IsAiming && !loading, dt);
            _string = loading ? Mathf.Max(Sings, Ramp(DrawFrom, DrawTo, done)) : 1f;
            float lowered = loading ? Ramp(0.03f, 0.18f, done) * (1f - Ramp(Laid + 0.02f, 1f, done)) : 0f;
            // Its nose goes up and its top turns to one: so the string can be drawn.
            HeldPose lower = _hold.Left.Holds
                ? Level(new Vector3(0.07f, -0.2f, 0.37f), new Vector3(-0.12f, 0.9f, -0.42f), new Vector3(-0.2f, 0.4f, 0.89f))
                : Level(new Vector3(0.1f, -0.12f, 0.4f), new Vector3(-0.1f, 0.86f, -0.5f), new Vector3(-0.42f, 0.38f, 0.82f));
            float strains = Mathf.Sin(Mathf.InverseLerp(DrawFrom, DrawTo, done) * Mathf.PI) * (loading ? 1f : 0f);
            HeldPose at = Moved(_rest.To(_guard, Mathf.SmoothStep(0f, 1f, _aims)).To(lower, lowered), 1f);
            return new HeldPose(at.Fist + new Vector3(0f, 0.012f, -0.012f) * strains, at.Turn);
        }

        private HeldPose Thrown()
        {
            bool more = _ranged.InHand > 0;
            HeldPose home = Home;
            float t = _sinceShot;
            HeldPose leaves = HeldPose.Of(new Vector3(0.09f, -0.07f, 0.62f), new Vector3(-0.05f, 0.25f, 0.97f), new Vector3(0f, -0.95f, 0.3f)),
                follows = HeldPose.Of(new Vector3(-0.02f, -0.3f, 0.52f), new Vector3(-0.2f, -0.7f, 0.68f), new Vector3(0f, -0.7f, -0.7f)),
                gone = HeldPose.Of(new Vector3(0.3f, -0.56f, 0.34f), new Vector3(0f, 0.5f, 0.85f), new Vector3(-0.2f, -0.8f, 0.5f));
            _emptyHand = t > Leaves && (t < Gone || !more);
            if (t < Leaves) return _loosedAt.To(leaves, Mathf.Sin(t / Leaves * Mathf.PI * 0.5f));
            if (t < Follows) return leaves.To(follows, Ramp(Leaves, Follows, t));
            if (t < Gone) return follows.To(gone, Ramp(Follows, Gone, t));
            return more ? gone.To(home, Ramp(Gone, Returned, t)) : gone;
        }

        private HandAt OnTheString()
        {
            HandAt hand = _hold.Right;
            hand.At += _hold.Pull * _string;
            return hand;
        }

        private void LateRanged()
        {
            BowConfig shoots = _ranged != null ? _ranged.Config : null;
            if (shoots == null) return;
            if (Strung && shoots.Mode == RangedMode.Draw) HandsOnBow();
            else if (Strung) HandsOnCrossbow();
            else
            {
                if (shoots.Mode == RangedMode.Thrown)
                    foreach (Transform held in _view) if (held.gameObject.activeSelf == _emptyHand && held.name == HeldModel.HolderName) held.gameObject.SetActive(!_emptyHand);
                if (_right != null) Hold(_right, _view, _hold.Right, _emptyHand ? 0.8f : 0f);
            }
        }

        private void HandsOnBow()
        {
            Placed onString = On(_view, OnTheString()), hand;
            Vector3 quiver = new Vector3(0.36f, -0.52f, 0.2f);
            Quaternion reaching = Quaternion.LookRotation(new Vector3(-0.3f, 0.3f, 0.9f), new Vector3(-0.35f, 0.9f, -0.2f));
            _keys.Clear();
            _keys.Add((0f, _handAt.Opened(0.2f)));
            _keys.Add((0.13f, new Placed(_handAt.At + new Vector3(0.035f, -0.01f, -0.045f), _handAt.Turn, 0.9f)));
            _keys.Add((AtQuiver - 0.06f, new Placed(quiver, reaching, 0.4f)));
            _keys.Add((AtQuiver, new Placed(quiver, reaching, 0f)));
            _keys.Add((OnString, onString));
            hand = _fetched >= OnString ? onString : Through(_fetched);
            LayShot(_fetched > AtQuiver && (_fetched > OnString || More), Mathf.InverseLerp(AtQuiver, OnString, _fetched), hand);
            // The elbow of the arm that draws goes out and back.
            if (_right != null) Hold(_right, hand, _hold.Right, Vector3.Lerp(SwingMotion.Elbow(hand.At, false), hand.At + new Vector3(0.25f, -0.05f, -0.13f), 0.35f + 0.65f * _string));
            if (_left != null && _left.gameObject.activeSelf) Hold(_left, _view, _hold.Left);
        }

        private void HandsOnCrossbow()
        {
            bool loading = _ranged.IsReloading, other = !_hold.Left.Holds;   // a small one is held by the right hand and loaded by the left
            float done = loading ? _ranged.Reload : 1f, side = other ? -1f : 1f;
            Vector3 string_ = _hold.String + _hold.Pull * _string;
            HandAt draws = new HandAt { At = string_ + new Vector3(0.045f * side, 0.004f, 0f), Along = Vector3.left * side, Knuckles = new Vector3(0f, 0.35f, 1f), Thick = 0.004f };
            HandAt lays = new HandAt { At = string_ + new Vector3(0f, 0.004f, _shotLength * 0.45f), Along = new Vector3(0f, 0.2f, 1f), Knuckles = Vector3.left * side, Thick = 0.004f };
            Placed belt = new Placed(new Vector3(0.34f * side, -0.54f, 0.28f), Quaternion.LookRotation(new Vector3(-0.5f * side, 0.2f, 0.8f), new Vector3(-0.3f * side, 0.8f, 0.4f)), 0f);
            Placed atEase = other ? belt : On(_view, _hold.Right), onString = On(_view, draws), inGroove = On(_view, lays);
            _keys.Clear();
            _keys.Add((0.05f, atEase));
            if (!other) _keys.Add((0.09f, atEase.Opened(0.7f)));
            _keys.Add((DrawFrom - 0.06f, onString.Opened(0.7f)));
            _keys.Add((DrawFrom, onString));
            _keys.Add((DrawTo, onString));
            _keys.Add((DrawTo + 0.03f, onString.Opened(0.7f)));
            _keys.Add((HasBolt - 0.02f, belt));
            _keys.Add((HasBolt, belt));
            _keys.Add((Laid, inGroove));
            _keys.Add((Laid + 0.03f, inGroove.Opened(0.7f)));
            if (!other) _keys.Add((Back - 0.03f, atEase.Opened(0.7f)));
            _keys.Add((Back, atEase));
            Placed hand = Through(done);
            LayShot((!loading || done > HasBolt) && More, loading ? Mathf.InverseLerp(HasBolt, Laid, done) : 1f, hand);

            ArmRig works = other ? _left : _right, holds = other ? _right : _left;
            // While it is open, the hand goes from the thickness of the stock to that of the string, and back.
            HandAt grip = other ? _hold.Right : _hold.Left, thin = loading && done > DrawFrom - 0.06f && done < Laid + 0.03f ? draws : _hold.Right;
            if (works != null)
            {
                works.gameObject.SetActive(!other || loading);
                if (works.gameObject.activeSelf) Hold(works, hand, thin, SwingMotion.Elbow(hand.At, works.Left), moves: true);
            }
            if (holds != null) Hold(holds, _view, grip);
        }

        // Where a hand is that goes from one place to the next.
        private Placed Through(float at)
        {
            if (at <= _keys[0].at) return _keys[0].hand;
            for (int i = 1; i < _keys.Count; i++)
                if (at < _keys[i].at) return _keys[i - 1].hand.To(_keys[i].hand, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_keys[i - 1].at, _keys[i].at, at)));
            return _keys[_keys.Count - 1].hand;
        }

        // The arrow or the bolt: in the hand that brings it, and then in its place on the weapon.
        private void LayShot(bool shown, float home, Placed hand)
        {
            if (_shot == null) return;
            if (_shot.gameObject.activeSelf != shown) _shot.gameObject.SetActive(shown);
            if (!shown) return;
            Vector3 nock = _hold.String + _hold.Pull * _string, ahead = (_hold.String + _hold.Lies - nock).normalized;
            float share = Mathf.SmoothStep(0f, 1f, home);
            Quaternion lies = Quaternion.LookRotation(ahead, Vector3.up);
            Vector3 middle = nock + ahead * (_shotLength * 0.5f);
            if (share < 1f)
            {
                Quaternion brought = Quaternion.Inverse(_view.localRotation) * Quaternion.LookRotation(new Vector3(-0.12f, 0.62f, 0.77f), Vector3.up);
                lies = Quaternion.Slerp(brought, lies, share);
                Vector3 held = _view.InverseTransformPoint(_camera.TransformPoint(hand.At));
                bool byNock = _ranged.Config.Mode == RangedMode.Draw;
                middle = Vector3.Lerp(held + lies * Vector3.forward * (_shotLength * (byNock ? 0.5f : 0.05f)), middle, share * share);
            }
            _shot.SetLocalPositionAndRotation(middle, lies);
        }
    }
}
