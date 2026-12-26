using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using Gravelight.Raid;
using Gravelight.Skills;
using Gravelight.UI;
using UnityEngine;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Evidence for design/combat-movesets.md: each of the 16 weapons in the hands, striking a bandit
    /// with its damage number showing; a head hit, a body hit and a leg hit; and a slash against a
    /// wall versus a thrust. Starts only when asked: <c>--weapon-shots &lt;dir&gt;</c>.
    /// </summary>
    public sealed class WeaponShotsDirector : MonoBehaviour
    {
        // Longer than the death clips (3.9 s), so each body is pictured where it comes to rest, not half way down.
        private const float DeathWait = 4.4f;

        private readonly StringBuilder _log = new StringBuilder();
        private string _dir;
        private FighterController _fighter;
        private SkillCaster _caster;
        private ScriptedFighterInput _input;
        private BanditAI _dummy;
        private BanditAI[] _spares = new BanditAI[0];
        private Vector3 _spot, _facing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string dir = Arg("--weapon-shots");
            if (string.IsNullOrEmpty(dir)) return;
            new GameObject(nameof(WeaponShotsDirector)).AddComponent<WeaponShotsDirector>()._dir = dir;
        }

        private static string Arg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }

        private IEnumerator Start()
        {
            var raid = FindFirstObjectByType<RaidSession>();
            _fighter = FindFirstObjectByType<FighterController>();
            if (raid == null || _fighter == null)
            {
                Debug.LogError("[Gravelight] Weapon shots: open AshfordManorGreybox first.");
                Application.Quit();
                yield break;
            }
            Directory.CreateDirectory(_dir);
            _input = new ScriptedFighterInput();
            _fighter.SetInput(_input);
            raid.BeginEphemeralRaid(PlayerClass.Fighter);
            _fighter.SetInput(_input);
            _caster = _fighter.GetComponent<SkillCaster>();
            yield return new WaitForSeconds(1f);

            // Every other enemy off; one bandit stands still as the target.
            BanditAI[] enemies = FindObjectsByType<BanditAI>(FindObjectsSortMode.None);
            _dummy = enemies.FirstOrDefault(b => b.Config != null && b.Config.Kind == EnemyKind.Bandit) ?? enemies.FirstOrDefault();
            foreach (BanditAI b in enemies) if (b != _dummy) b.gameObject.SetActive(false);
            // More bandits stand by to take the place of one that dies.
            _spares = enemies.Where(b => b != _dummy && b.Config != null && b.Config.Kind == EnemyKind.Bandit).ToArray();
            raid.Carry.Gear.Add("arrows", 60);
            raid.Carry.Gear.Add("bolts", 60);
            if (_dummy == null)
            {
                Log("No enemy to strike.");
                Finish();
                yield break;
            }
            ClearSpot(_fighter.transform, out _spot, out _facing);
            Log($"Standing at {_spot}, facing {_facing}.");

            int n = 1;
            foreach (ClassConfig cls in _caster.Roster.Classes)
            {
                if (cls == null || cls.Weapons == null) continue;
                foreach (WeaponConfig w in cls.Weapons)
                {
                    if (w == null) continue;
                    ClassConfig armed = cls.WithWeapon(w.ItemId);
                    _caster.ApplyClass(armed, new SkillId[0], new PerkId[0]);
                    yield return Strike($"weapon-{n:00}-{cls.Class.ToString().ToLowerInvariant()}-{w.ItemId.Replace('_', '-')}", armed, w);
                    n++;
                }
            }

            // Zones: the same longsword cut aimed at the head, the chest and the legs.
            ClassConfig fighter = _caster.Roster.Find(PlayerClass.Fighter);
            _caster.ApplyClass(fighter, new SkillId[0], new PerkId[0]);
            yield return Zone("zones-01-head-overhead", 0f, SwingPath.Overhead);
            yield return Zone("zones-02-body-slash", 8f, SwingPath.SlashRightToLeft);
            yield return Zone("zones-03-legs-low-sweep", 10f, SwingPath.SweepLow);
            _fighter.Sword.SetWeapon(fighter.Weapon);

            // Walls: a wide slash beside a wall stops; a thrust does not.
            yield return Walls(fighter);

            // Deaths: each kind of enemy bled, killed and left to fall, to show the body and the blood lie on the floor.
            int d = 1;
            foreach (BanditAI kind in enemies.Where(b => b != null && b.Config != null).GroupBy(b => b.Config.Kind).Select(g => g.FirstOrDefault(b => !b.IsDead)))
            {
                if (kind == null) continue;
                _dummy = kind;
                _spares = new BanditAI[0];
                Stand(22f, 3.2f);
                yield return new WaitForSeconds(0.3f);
                for (int i = 0; i < 3; i++)
                {
                    kind.Wound(8f, _spot);
                    yield return new WaitForSeconds(0.25f);
                }
                kind.Wound(100000f, _spot);
                yield return new WaitForSeconds(DeathWait);
                float lowest = float.MaxValue, highest = float.MinValue;
                foreach (Renderer r in kind.GetComponentsInChildren<Renderer>())
                {
                    if (!r.enabled || r is LineRenderer) continue;
                    lowest = Mathf.Min(lowest, r.bounds.min.y);
                    highest = Mathf.Max(highest, r.bounds.max.y);
                }
                Log($"Death {kind.Config.Kind}: root y {kind.transform.position.y:0.00}, body from {lowest:0.00} to {highest:0.00}.");
                yield return Shot($"death-{d:00}-{kind.Config.Kind.ToString().ToLowerInvariant()}");
                kind.gameObject.SetActive(false);
                d++;
            }

            File.WriteAllText(Path.Combine(_dir, "weapon-shots-log.txt"), _log.ToString());
            yield return new WaitForSecondsRealtime(0.5f);
            Finish();
        }

        /// <summary>Where <paramref name="player"/> could stand near by, and which of eight ways to face, with 5 m clear ahead and some to the sides.</summary>
        internal static void ClearSpot(Transform player, out Vector3 spot, out Vector3 facing)
        {
            Vector3 start = player.position;
            for (int r = 0; r < 4; r++)
            for (int k = 0; k < 8; k++)
            {
                Vector3 dir = Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward;
                Vector3 from = start + Quaternion.Euler(0f, r * 90f, 0f) * Vector3.forward * (r * 2f) + Vector3.up * 1.2f;
                Vector3 side = Vector3.Cross(Vector3.up, dir);
                if (Physics.Raycast(from, dir, 5f) || Physics.Raycast(from, side, 2.6f) || Physics.Raycast(from, -side, 2.6f)) continue;
                spot = new Vector3(from.x, start.y, from.z);
                facing = dir;
                return;
            }
            spot = start;
            facing = player.forward;
        }

        private void Stand(float pitch, float targetDistance)
        {
            var cc = _fighter.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            _fighter.transform.position = _spot;
            if (cc != null) cc.enabled = true;
            float yaw = Mathf.Atan2(_facing.x, _facing.z) * Mathf.Rad2Deg;
            _fighter.SetViewAngles(yaw, pitch);
            if (_dummy.IsDead)
            {
                _dummy.gameObject.SetActive(false);
                BanditAI next = _spares.FirstOrDefault(b => b != null && !b.IsDead);
                if (next != null) _dummy = next;
            }
            _dummy.gameObject.SetActive(true);
            _dummy.Stagger(30f, _dummy.transform.position, 0f);   // stands still, upright
            _dummy.transform.position = _spot + _facing * targetDistance;
            _dummy.transform.rotation = Quaternion.LookRotation(-_facing);
            if (_dummy.Health != null) _dummy.Health.Heal(10000f);
            _fighter.Health.Heal(10000f);
            Physics.SyncTransforms();
        }

        private IEnumerator Strike(string name, ClassConfig armed, WeaponConfig w)
        {
            bool ranged = armed.Bow != null;
            float distance = ranged ? 6f : InReach();
            Stand(ranged ? 4f : 6f, distance);
            yield return new WaitForSeconds(0.4f);
            if (!ranged) AimAtChest();
            float before = _dummy.Health != null ? _dummy.Health.Current : 0f;
            int shown = Shown();
            if (ranged)
            {
                _input.AttackHeld = true;
                yield return new WaitForSeconds(armed.Bow.Mode == RangedMode.Draw ? armed.Bow.DrawTime + 0.1f : 0.1f);
                _input.AttackHeld = false;
                yield return new WaitForSeconds(Mathf.Min(0.5f, distance / Mathf.Max(5f, armed.Bow.MaxSpeed)) + 0.06f);
            }
            else
            {
                _input.PressAttack();
                SwingStep s = armed.Weapon.Steps[0];
                yield return new WaitForSeconds(s.Windup + s.Active * 0.6f);
            }
            yield return Shot(name);
            yield return new WaitForSeconds(0.6f);
            float dealt = before - (_dummy.Health != null ? _dummy.Health.Current : 0f);
            string number = Shown() != shown ? DamageNumbers.Instance.Last : "none";
            string moves = armed.Bow != null ? $"{armed.Bow.Mode} {armed.Bow.MaxDamage:0}" : string.Join(" · ", armed.Weapon.Steps.Select(x => $"{x.Name} {x.Path} {x.Damage:0}"));
            Log($"{name}: {w.DisplayName} ({moves}); {(ranged ? "" : $"blade {_fighter.Sword.BladeLength:0.00} m, reach {_fighter.Sword.Reach:0.00} m, target at {distance:0.00} m, hit {_fighter.Sword.LastAlongBlade:0.00} up the blade (x{_fighter.Sword.LastSweetSpot:0.00}); ")}stand-in {(_caster.StandIn != null)}, model {(_caster.HeldModel != null)}; dealt {dealt:0.#}, number {number}, zone {_dummy.LastHitZone}");
            yield return new WaitForSeconds(0.8f);
        }

        // Where a target stands for a fair swing with the drawn weapon: its middle about 0.3 m inside
        // the tip, so the outer blade goes in; never so close that the fist is inside it.
        private float InReach() => Mathf.Clamp(Mathf.Max(_fighter.Sword.Reach - 0.3f, LongswordAttack.ArmLength + 0.15f), 0.78f, 2.4f);

        private static int Shown() => DamageNumbers.Instance != null ? DamageNumbers.Instance.Shown : 0;

        // Looks at the target's chest, as a player would, whatever pose the stagger left it in.
        private void AimAtChest()
        {
            Camera cam = Camera.main;
            if (cam == null || _dummy == null) return;
            Vector3 chest = _dummy.transform.position + Vector3.up * _dummy.HitHeight * 0.55f;
            Vector3 to = chest - cam.transform.position;
            float flat = new Vector2(to.x, to.z).magnitude;
            float yaw = Mathf.Atan2(_facing.x, _facing.z) * Mathf.Rad2Deg;
            _fighter.SetViewAngles(yaw, Mathf.Atan2(-to.y, flat) * Mathf.Rad2Deg);
        }

        private IEnumerator Zone(string name, float pitch, SwingPath path)
        {
            Stand(pitch, InReach());
            var one = ScriptableObject.CreateInstance<LongswordConfig>();
            SwingStep s = one.Steps[0];
            s.Path = path;
            s.Name = path.ToString();
            one.Steps = new[] { s };
            _fighter.Sword.SetWeapon(one);
            yield return new WaitForSeconds(1.2f);
            int shown = Shown();
            _input.PressAttack();
            yield return new WaitForSeconds(s.Windup + s.Active + 0.05f);
            yield return Shot(name);
            string number = Shown() != shown ? DamageNumbers.Instance.Last : "none";
            Log($"{name}: pitch {pitch}, zone {_dummy.LastHitZone}, number {number}");
            yield return new WaitForSeconds(1f);
        }

        private IEnumerator Walls(ClassConfig fighter)
        {
            _dummy.gameObject.SetActive(false);
            Stand(6f, 50f);
            _dummy.gameObject.SetActive(false);
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Gravelight.Game.RuntimeLit.Apply(wall.GetComponent<Renderer>());
            Vector3 side = Vector3.Cross(Vector3.up, _facing);
            wall.transform.position = _spot + side * 1.1f + _facing * 1.5f + Vector3.up * 1.5f;
            wall.transform.rotation = Quaternion.LookRotation(_facing);
            wall.transform.localScale = new Vector3(0.2f, 3f, 4f);
            Physics.SyncTransforms();
            int bounces = 0;
            Action<Vector3> count = _ => bounces++;
            _fighter.Sword.OnBounced += count;
            yield return new WaitForSeconds(0.5f);

            LongswordConfig slash = ScriptableObject.CreateInstance<LongswordConfig>();
            slash.Steps = new[] { fighter.Weapon.Steps.First(st => st.Path != SwingPath.Thrust) };
            slash.Steps[0].Path = SwingPath.SlashRightToLeft;
            _fighter.Sword.SetWeapon(slash);
            _input.PressAttack();
            yield return new WaitForSeconds(slash.Steps[0].Windup + 0.06f);
            yield return Shot("walls-01-slash-stops");
            yield return new WaitForSeconds(1f);
            int slashBounces = bounces;

            LongswordConfig thrust = ScriptableObject.CreateInstance<LongswordConfig>();
            thrust.Steps = new[] { slash.Steps[0] };
            thrust.Steps[0].Path = SwingPath.Thrust;
            _fighter.Sword.SetWeapon(thrust);
            _input.PressAttack();
            yield return new WaitForSeconds(thrust.Steps[0].Windup + thrust.Steps[0].Active * 0.8f);
            yield return Shot("walls-02-thrust-clear");
            yield return new WaitForSeconds(1f);
            Log($"Walls: slash bounced {slashBounces}, thrust bounced {bounces - slashBounces}.");
            _fighter.Sword.OnBounced -= count;
            _fighter.Sword.SetWeapon(fighter.Weapon);
            Destroy(wall);
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, name + ".png"));
            yield return null;
        }

        private void Log(string line)
        {
            _log.AppendLine(line);
            Debug.Log("[Gravelight weapon shots] " + line);
        }

        private void Finish()
        {
            Time.timeScale = 1f;
            Application.Quit();
        }
    }
}
