using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Game;
using UnityEngine;

namespace Gravelight.Player
{
    /// <summary>
    /// An arrow, bolt, thrown knife or spell in flight: falls under gravity, damages the first thing
    /// it hits that can be damaged (in the zone it strikes), and stays in that, or in a wall, by its point for
    /// a while. A spell goes out in a flash, and an orb's bursts; a thrown knife that met no wall falls to the
    /// floor and lies there until its owner walks over it.
    /// <example><code>
    /// ArrowProjectile arrow = ArrowProjectile.Loose(fighter, eyes.position, eyes.forward * 55f, 40f, longbow);
    /// arrow.OnHit += (enemy, result) => Mark(enemy);
    /// </code></example>
    /// </summary>
    public sealed class ArrowProjectile : MonoBehaviour
    {
        private const float PickUpDistance = 2f;
        // How far its point goes into a wall, metres.
        private const float Depth = 0.06f;
        // It is drawn leaving the hand and is on its line of flight after this far, metres.
        private const float OnLineAfter = 5f;
        // A knife that falls: how it starts down, how fast that grows (metres a second), and how it turns over, degrees a second.
        private const float FallSpeed = 1.5f, FallGravity = 12f, ThrownBack = 0.8f;
        private static readonly Vector3 Tumble = new Vector3(300f, 0f, 130f);
        // The flash a spell goes out in: a small one's width, metres, and how long it is seen, seconds.
        private const float FlashSize = 0.7f, FlashSeconds = 0.22f;

        private FighterController _owner;
        private Transform _drawn;
        private Vector2 _aside;
        private Color _color;
        private Vector3 _velocity;
        private float _gravity;
        private float _damage;
        private float _life;
        private float _stuckLife, _bodyLife;
        private float _flown;
        private bool _stuck, _inBody, _falls, _round;
        private float _radius = 0.1f;
        // Where its point is ahead of its middle; how high its middle is over the floor it lies on, and the turn that lays it flat.
        private float _point, _lying, _flat;

        /// <summary>Raised on hitting something that can be damaged, with the result.</summary>
        public event System.Action<IDamageable, DamageResult> OnHit;

        /// <summary>Burst radius on impact, metres (0 = none). Everything inside takes the damage once, at 1x.</summary>
        public float BurstRadius { get; set; }
        /// <summary>What kind of damage it does.</summary>
        public DamageKind Kind { get; set; } = DamageKind.Physical;
        /// <summary>The thrower a thrown knife goes back to when walked over; null for arrows.</summary>
        public RangedAttack PickUpBy { get; set; }
        /// <summary>True once it has stopped (stuck in a wall or in someone, or lying where it fell).</summary>
        public bool IsStuck => _stuck;

        /// <summary>Looses one shot of the weapon <paramref name="shot"/>, which says how it flies and what it looks like.</summary>
        /// <param name="hand">Where the weapon that looses it is, to the right of the line of flight and above it, metres: it is drawn leaving from there.</param>
        public static ArrowProjectile Loose(FighterController owner, Vector3 from, Vector3 velocity, float damage, BowConfig shot, Vector2 hand = default)
        {
            var arrow = new GameObject("Arrow").AddComponent<ArrowProjectile>();
            arrow._owner = owner;
            arrow._velocity = velocity;
            arrow._gravity = shot.Gravity;
            arrow._damage = damage;
            arrow._life = shot.Lifetime;
            arrow._stuckLife = shot.StuckLifetime;
            arrow._bodyLife = shot.BodyLifetime;
            arrow.BurstRadius = shot.BurstRadius;
            arrow._drawn = new GameObject("Drawn").transform;
            arrow._drawn.SetParent(arrow.transform, false);
            arrow.Draw(shot);   // measured before it is turned
            arrow.transform.SetPositionAndRotation(from, Quaternion.LookRotation(velocity));
            arrow._aside = hand;
            arrow._drawn.localPosition = hand;
            return arrow;
        }

        // Shows what flies, and takes its measure.
        private void Draw(BowConfig shot)
        {
            float size = shot.ProjectileSize;
            _color = shot.ArrowColor;
            _round = shot.RoundProjectile;
            if (_round)
            {
                _radius = Mathf.Max(0.05f, size * 0.5f);
                if (!SpellGlow.Ball(_drawn, _color, size)) RuntimeLit.Shape(PrimitiveType.Sphere, _drawn, Vector3.one * size, _color, 6f);
                return;
            }
            _radius = Mathf.Max(0.1f, size * 2f);
            _point = _radius + Depth;   // when it is felt to touch a wall, it is that far in
            Transform model = shot.ProjectileModel != null
                ? Instantiate(shot.ProjectileModel, _drawn).transform
                : RuntimeLit.Shape(PrimitiveType.Cube, _drawn, new Vector3(size, size, shot.ProjectileLength), _color).transform;
            Bounds b = ModelFit.LocalBounds(_drawn, model.gameObject);
            if (b.size.z <= 0f) return;
            float fit = shot.ProjectileLength / b.size.z;
            model.localScale *= fit;
            model.localPosition = Vector3.forward * (_point - b.max.z * fit);
            _flat = b.size.x < b.size.y ? 90f : 0f;
            _lying = Mathf.Min(b.size.x, b.size.y) * fit * 0.5f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_stuck)
            {
                if (PickUpBy != null && _owner != null && !_owner.IsDead
                    && (_owner.transform.position - transform.position).sqrMagnitude < PickUpDistance * PickUpDistance
                    && PickUpBy.PickUp())
                {
                    Destroy(gameObject);
                    return;
                }
                if (PickUpBy != null) return;   // knives wait to be picked up
                _stuckLife -= dt;
                if (_stuckLife <= 0f) Destroy(gameObject);
                return;
            }
            if (_falls)
            {
                Fall(dt);
                return;
            }

            _life -= dt;
            if (_life <= 0f)
            {
                if (PickUpBy != null) Drop();
                else Destroy(gameObject);
                return;
            }

            _velocity += Vector3.down * (_gravity * dt);
            Vector3 step = _velocity * dt;
            float distance = step.magnitude;
            if (distance > 0f)
            {
                Vector3 from = transform.position;
                // Enemies: exact test against their bodies. Walls: physics.
                bool enemy = EnemyHits.FirstAlong(from, from + step, _radius, out BanditAI bandit, out float along, out HitZone zone);
                float enemyDistance = enemy ? along * distance : float.MaxValue;
                bool wall = Physics.SphereCast(from, _radius, step / distance, out RaycastHit hit, distance,
                                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                            && (_owner == null || !hit.collider.transform.IsChildOf(_owner.transform))
                            && hit.collider.GetComponentInParent<BanditAI>() == null;
                if (wall && hit.distance < enemyDistance)
                {
                    transform.position = from + step / distance * hit.distance;
                    if (!GoesOut(null)) StickIn(hit, step / distance);
                    return;
                }
                if (enemy)
                {
                    float damage = _damage * (_owner != null ? _owner.Modifiers.DamageDealt : 1f);
                    Vector3 point = from + step * along;
                    DamageResult result = bandit.ReceiveHit(new Hit(damage, _owner != null ? _owner.transform.position : from,
                        _owner != null ? _owner.gameObject : null, Kind, zone, point));
                    OnHit?.Invoke(bandit, result);
                    transform.position = point;
                    if (GoesOut(bandit)) return;
                    if (PickUpBy != null || !StickIn(bandit, result.Outcome == HitOutcome.Blocked, step / distance)) Drop();
                    return;
                }
            }

            transform.position += step;
            _flown += distance;
            _drawn.localPosition = Vector2.Lerp(_aside, Vector2.zero, _flown / OnLineAfter);
            if (_velocity.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(_velocity);
        }

        // A spell ends in light where it strikes, and an orb hurts what is near. False for what is solid.
        private bool GoesOut(BanditAI struck)
        {
            if (!_round && BurstRadius <= 0f) return false;
            if (BurstRadius > 0f) Burst(struck);
            // A little back along its way, so that what it struck does not hide it.
            Vector3 back = -_velocity.normalized;
            SpellGlow.Flash(transform.position + back * _radius, _color, Mathf.Max(FlashSize, BurstRadius * 2f), FlashSeconds, back);
            Destroy(gameObject);
            return true;
        }

        // Comes to rest in what it struck, its point a little way in.
        private void StickIn(in RaycastHit wall, Vector3 along)
        {
            // It is felt out with a ball, which touches a slanting wall with its side: the point goes on to where the flight itself meets it.
            bool ahead = wall.collider.Raycast(new Ray(transform.position, along), out RaycastHit straight, 1f);
            transform.SetPositionAndRotation((ahead ? straight.point : wall.point) + along * (Depth - _point), Quaternion.LookRotation(along));
            _drawn.localPosition = Vector3.zero;
            _stuck = true;
        }

        // Comes to rest in whom it struck, or in the shield they caught it with, and goes where that goes. False when they caught it with nothing it could stay in.
        private bool StickIn(BanditAI struck, bool caught, Vector3 along)
        {
            Vector3 point;
            Transform holds;
            if (!caught) BodyHold.Find(struck, transform.position, along, out point, out holds);
            else if (!BodyHold.FindInShield(struck, transform.position, along, out point, out holds)) return false;
            transform.SetPositionAndRotation(point - along * _point, Quaternion.LookRotation(along));
            transform.SetParent(holds, true);
            _drawn.localPosition = Vector3.zero;
            _stuckLife = _bodyLife;
            _stuck = _inBody = true;
            return true;
        }

        // Whom it is in has been put away, perhaps to be used again.
        private void OnDisable()
        {
            if (_inBody) Destroy(gameObject);
        }

        // A knife that struck someone, or flew its time out, falls to the floor; so does an arrow that was struck aside.
        private void Drop()
        {
            _velocity = Vector3.down * FallSpeed - Vector3.ProjectOnPlane(_velocity, Vector3.up).normalized * ThrownBack;
            _drawn.localPosition = Vector3.zero;
            _falls = true;
        }

        private void Fall(float dt)
        {
            float floor = BloodFx.FloorUnder(transform.position) + _lying;
            _velocity += Vector3.down * (FallGravity * dt);
            Vector3 at = transform.position + _velocity * dt;
            if (at.y > floor)
            {
                transform.position = at;
                transform.Rotate(Tumble * dt, Space.Self);
                return;
            }
            Vector3 ahead = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (ahead.sqrMagnitude < 0.0001f) ahead = Vector3.ProjectOnPlane(transform.up, Vector3.up);
            transform.SetPositionAndRotation(new Vector3(at.x, floor, at.z), Quaternion.LookRotation(ahead) * Quaternion.Euler(0f, 0f, _flat));
            _stuck = true;
        }

        // Every other living enemy inside the burst takes the damage at 1x.
        private void Burst(BanditAI already)
        {
            float damage = _damage * (_owner != null ? _owner.Modifiers.DamageDealt : 1f);
            var living = BanditAI.Living;
            for (int i = living.Count - 1; i >= 0; i--)
            {
                BanditAI b = living[i];
                if (b == null || b.IsDead || b == already) continue;
                Vector3 centre = b.transform.position + Vector3.up * (b.HitHeight * 0.5f);
                if ((centre - transform.position).magnitude > BurstRadius + b.HitRadius) continue;
                DamageResult result = b.ReceiveHit(new Hit(damage, transform.position, _owner != null ? _owner.gameObject : null, Kind, HitZone.Torso, centre));
                OnHit?.Invoke(b, result);
            }
        }
    }
}
