using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Raid;
using Gravelight.Skills;
using UnityEngine;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Evidence for what is shot, cast, set down and spilt: each of these held still for a moment in the game's own light,
    /// from the player's eyes and from near by. Starts only when asked: <c>--fx-shots &lt;dir&gt;</c>.
    /// </summary>
    [DefaultExecutionOrder(-900)]   // the eye is moved before the pictures that turn to it
    public sealed class EffectShotsDirector : MonoBehaviour
    {
        // The picture is smoothed over several frames: those of a moving thing are let go by before it is taken.
        private const int SettleFrames = 14;
        // What flies is waited for with time slowed down this much, so that it is caught near where it is wanted.
        private const float Slowed = 0.12f;
        // How far from a wall the shots at it come from, metres.
        private const float WallShotFrom = 3.2f;

        private readonly StringBuilder _log = new StringBuilder();
        private string _dir;
        private RaidSession _raid;
        private FighterController _fighter;
        private SkillCaster _caster;
        private RangedAttack _ranged;
        private ScriptedFighterInput _input;
        private Transform _camera;
        private Vector3 _eyePlace;
        private Quaternion _eyeTurn;
        private (Vector3 from, Vector3 at)? _near;
        private readonly List<Renderer> _hands = new List<Renderer>();
        private List<BanditAI> _people;
        private Vector3 _spot, _facing, _side;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "--fx-shots");
            if (at < 0 || at + 1 >= args.Length) return;
            new GameObject(nameof(EffectShotsDirector)).AddComponent<EffectShotsDirector>()._dir = args[at + 1];
        }

        private IEnumerator Start()
        {
            _raid = FindFirstObjectByType<RaidSession>();
            _fighter = FindFirstObjectByType<FighterController>();
            if (_raid == null || _fighter == null)
            {
                Debug.LogError("[Gravelight] Effect shots: open AshfordManorGreybox first.");
                Application.Quit();
                yield break;
            }
            Directory.CreateDirectory(_dir);
            _input = new ScriptedFighterInput();
            _raid.BeginEphemeralRaid(PlayerClass.Ranger);
            _fighter.SetInput(_input);
            _caster = _fighter.GetComponent<SkillCaster>();
            _ranged = _fighter.GetComponent<RangedAttack>();
            _camera = Camera.main.transform;
            _eyePlace = _camera.localPosition;
            _eyeTurn = _camera.localRotation;
            yield return new WaitForSeconds(1f);

            BanditAI[] all = FindObjectsByType<BanditAI>(FindObjectsSortMode.None);
            _people = all.Where(b => b.Config != null && b.Config.Kind == EnemyKind.Bandit).ToList();
            BanditConfig cultist = all.Select(b => b.Config).FirstOrDefault(c => c != null && c.Ranged), bones = all.Select(b => b.Config).FirstOrDefault(c => c != null && c.BleedsDust);
            foreach (BanditAI b in all) b.gameObject.SetActive(false);
            Vector3 wall = LitWall();
            _side = Vector3.Cross(Vector3.up, _facing);
            Vector3 toWall = -_facing;
            Log($"Standing at {_spot}, facing {_facing}; the wall is at {wall}.");

            int n = 1;
            foreach (ClassConfig cls in _caster.Roster.Classes)
                foreach (WeaponConfig w in cls.Weapons)
                {
                    ClassConfig armed = w != null ? cls.WithWeapon(w.ItemId) : null;
                    if (armed == null || armed.Bow == null) continue;
                    yield return Shots($"fx-{n++:00}-{w.ItemId.Replace('_', '-')}", armed, wall, toWall);
                }
            yield return CultistsBolt(cultist);
            yield return Fireball();
            yield return Nova();
            yield return Lightning();
            yield return Volley();
            yield return Snare();
            yield return Blood("blood", _people[0].BloodColor, false);
            if (bones != null) yield return Blood("bone", bones.BloodColor, true);

            File.WriteAllText(Path.Combine(_dir, "fx-shots-log.txt"), _log.ToString());
            yield return new WaitForSecondsRealtime(0.5f);
            Time.timeScale = 1f;
            Application.Quit();
        }

        // ------------------------------------------------------------------ what is pictured

        // A weapon's shot in the air, in a wall, and where it struck someone.
        private IEnumerator Shots(string name, ClassConfig armed, Vector3 wall, Vector3 toWall)
        {
            _caster.ApplyClass(armed, new SkillId[0], new PerkId[0]);
            Stand(_spot, _facing, 2f);
            yield return new WaitForSeconds(0.9f);
            ArrowProjectile shot = Loose();
            bool spell = armed.Bow.RoundProjectile;
            yield return Travelled(shot.transform, spell ? 2.2f : 0.6f);
            yield return Still(name + "-a-eyes");
            Go();
            yield return Travelled(shot.transform, spell ? 0.1f : 0.7f);
            Vector3 at = Middle(shot.gameObject);
            float off = spell ? 1.1f : Mathf.Max(0.35f, armed.Bow.ProjectileLength * 0.95f);
            yield return Still(name + "-b-side", at + _side * off + Vector3.up * off * 0.35f - _facing * off * 0.2f, at);
            Go();
            Destroy(shot.gameObject);

            Stand(wall - toWall * WallShotFrom, toWall, 2f);
            yield return new WaitForSeconds(0.5f);
            shot = Loose();
            yield return Stopped(shot, p => at = p);
            float back = spell ? 1.8f : 0.8f;
            yield return Still(name + "-c-wall", at - toWall * back - _side * back + Vector3.up * back * 0.3f, at);
            Go();
            if (shot != null) Destroy(shot.gameObject);

            Stand(_spot, _facing, 6f);   // at the chest: any higher and it goes past the neck
            Put(_people[0], _spot + _facing * 3.5f);
            yield return new WaitForSeconds(0.4f);
            shot = Loose();
            yield return Stopped(shot, p => at = p);
            yield return Still(name + "-d-struck", at - _facing * (spell ? 2.2f : 1.1f) + _side * (spell ? 1.2f : 0.8f) + Vector3.up * 0.3f, at);
            _people[0].gameObject.SetActive(false);
            if (shot != null) yield return Still(name + "-d-floor", at - _facing * 0.35f + _side * 0.15f + Vector3.up * 0.45f, at);   // a knife waits to be picked up
            Go();
            if (shot != null) Destroy(shot.gameObject);
            Log($"{name}: {armed.Bow.name}, {armed.Bow.ProjectileLength:0.00} m long, model {(armed.Bow.ProjectileModel != null ? armed.Bow.ProjectileModel.name : "none")}, {armed.Bow.MaxSpeed:0} m/s.");
        }

        private IEnumerator CultistsBolt(BanditConfig cultist)
        {
            if (cultist == null) yield break;
            Stand(_spot, _facing, 0f);
            yield return new WaitForSeconds(0.3f);
            Vector3 from = _spot + _facing * 4.8f + Vector3.up * 1.4f;
            EnemyBolt bolt = EnemyBolt.Launch(null, _fighter, from, _spot + Vector3.up * 1.4f + _side * 0.9f, cultist.BoltSpeed, 0f, cultist.BoltColor);
            yield return Travelled(bolt.transform, 1.6f);
            yield return Still("fx-07-cultist-bolt-a-eyes");
            if (bolt != null) yield return Still("fx-07-cultist-bolt-b-side", bolt.transform.position + _side * 1.1f + _facing * 0.4f, bolt.transform.position - _facing * 0.1f);
            Go();
            if (bolt != null) Destroy(bolt.gameObject);
        }

        private IEnumerator Fireball()
        {
            yield return Learn(PlayerClass.Wizard, SkillId.Fireball);
            Put(_people[0], _spot + _facing * 5f);
            yield return new WaitForSeconds(0.3f);
            _input.PressSkill(0);
            FireballProjectile ball = null;
            for (float until = Time.time + 1f; Time.time < until && ball == null; ball = FindFirstObjectByType<FireballProjectile>()) yield return null;
            if (ball != null) yield return Travelled(ball.transform, 1.8f);
            yield return Still("fx-08-fireball-a-eyes");
            if (ball != null) yield return Still("fx-08-fireball-b-side", ball.transform.position + _side * 2f + Vector3.up * 0.2f, ball.transform.position);
            Go();
            for (float until = Time.time + 2f; Time.time < until && ball != null;) yield return null;
            yield return new WaitForSeconds(0.06f);
            yield return Still("fx-08-fireball-c-burst");
            Go();
            yield return new WaitForSeconds(0.14f);
            yield return Still("fx-08-fireball-d-burst");
            yield return Still("fx-08-fireball-e-burst-beside", _spot + _facing * 1.5f + _side * 3.2f + Vector3.up * 1.6f, _spot + _facing * 5f + Vector3.up * 1.3f);
            Go();
            yield return new WaitForSeconds(0.25f);
            yield return Still("fx-08-fireball-f-smoke");
            Go();
            yield return new WaitForSeconds(1f);
            _people[0].gameObject.SetActive(false);
        }

        private IEnumerator Nova()
        {
            yield return Learn(PlayerClass.Wizard, SkillId.FrostNova);
            Put(_people[0], _spot + _facing * 2.4f - _side * 0.7f);
            Stand(_spot, _facing, 16f);
            yield return new WaitForSeconds(0.3f);
            _input.PressSkill(0);
            for (float until = Time.time + 1f; Time.time < until && FindFirstObjectByType<IceRing>() == null;) yield return null;
            for (int i = 1; i <= 3; i++) yield return Now($"fx-09-frost-nova-frame-{i}");   // not one frame of it may be odd
            float began = Time.time;
            yield return new WaitForSeconds(0.12f);
            yield return Still("fx-09-frost-nova-a-rising");
            Go();
            yield return new WaitForSeconds(Mathf.Max(0f, began + 0.6f - Time.time));
            yield return Still("fx-09-frost-nova-b-eyes");
            Vector3 middle = _spot + Vector3.up * 0.3f;
            yield return Still("fx-09-frost-nova-c-outside", _spot + _facing * 4.6f + _side * 1.6f + Vector3.up * 2.1f, middle);
            yield return Still("fx-09-frost-nova-d-near", _spot + _facing * 2.2f + _side * 2.2f + Vector3.up * 0.9f, _spot + _facing * 2f - _side * 0.2f + Vector3.up * 0.2f);
            Go();
            yield return new WaitForSeconds(Mathf.Max(0f, began + 1.62f - Time.time));
            yield return Still("fx-09-frost-nova-e-sinking");
            Go();
            _people[0].gameObject.SetActive(false);
            yield return new WaitForSeconds(0.6f);
        }

        private IEnumerator Lightning()
        {
            yield return Learn(PlayerClass.Wizard, SkillId.ChainLightning);
            Put(_people[0], _spot + _facing * 4.6f);
            if (_people.Count > 1) Put(_people[1], _spot + _facing * 5f + _side * 1.9f);
            yield return new WaitForSeconds(0.4f);
            _input.PressSkill(0);
            for (float until = Time.time + 1f; Time.time < until && GameObject.Find("Lightning") == null;) yield return null;
            yield return null;
            yield return null;
            yield return Still("fx-10-chain-lightning-a-eyes");
            yield return Still("fx-10-chain-lightning-b-side", _spot + _facing * 2.2f + _side * 2.5f + Vector3.up * 1.7f, _spot + _facing * 3.6f + Vector3.up * 1.2f);
            Go();
            foreach (BanditAI b in _people) b.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.4f);
        }

        private IEnumerator Volley()
        {
            yield return Learn(PlayerClass.Ranger, SkillId.Volley);
            RangerSkillsConfig tuning = _caster.RangerSkills;
            Put(_people[0], _spot + _facing * 4.8f);
            yield return new WaitForSeconds(0.4f);
            _input.PressSkill(0);
            yield return new WaitForSeconds(tuning.VolleyDelay + tuning.VolleyWaveInterval - 0.02f);
            yield return Still("fx-11-volley-a-falling");
            Go();
            yield return new WaitForSeconds(tuning.VolleyWaveInterval * tuning.VolleyWaves);
            yield return Still("fx-11-volley-b-standing");
            FallingArrow one = FindObjectsByType<FallingArrow>(FindObjectsSortMode.None).OrderBy(a => (a.transform.position - _spot).sqrMagnitude).FirstOrDefault();
            if (one != null) yield return Still("fx-11-volley-c-near", one.transform.position - _facing * 0.9f + _side * 0.4f + Vector3.up * 0.7f, one.transform.position + Vector3.up * 0.25f);
            Go();
            foreach (FallingArrow a in FindObjectsByType<FallingArrow>(FindObjectsSortMode.None)) Destroy(a.gameObject);
            _people[0].gameObject.SetActive(false);
        }

        private IEnumerator Snare()
        {
            yield return Learn(PlayerClass.Ranger, SkillId.SnareTrap);
            Stand(_spot + _facing * 1.4f, _facing, 0f);
            yield return new WaitForSeconds(0.4f);
            _input.PressSkill(0);
            yield return new WaitForSeconds(0.3f);
            Stand(_spot, _facing, 38f);
            yield return new WaitForSeconds(0.2f);
            yield return Still("fx-12-snare-a-set");
            Vector3 trap = _spot + _facing * 1.4f;
            yield return Still("fx-12-snare-b-near", trap - _facing * 0.75f + _side * 0.35f + Vector3.up * 0.6f, trap);
            Go();
            Put(_people[0], trap + _facing * 0.12f);
            yield return new WaitForSeconds(0.35f);
            yield return Still("fx-12-snare-c-shut");
            SprungSnare shut = FindFirstObjectByType<SprungSnare>();
            Vector3 leg = shut != null ? shut.transform.position : trap;
            yield return Still("fx-12-snare-d-leg", leg - _facing * 0.85f + _side * 0.45f + Vector3.up * 0.55f, leg + Vector3.up * 0.12f);
            Go();
            if (shut != null) Destroy(shut.gameObject);
            _people[0].gameObject.SetActive(false);
        }

        // Thrown from a cut in the chest at someone's height.
        private IEnumerator Blood(string what, Color color, bool dry)
        {
            Stand(_spot, _facing, 6f);
            yield return new WaitForSeconds(0.3f);
            Vector3 cut = _spot + _facing * 2f + Vector3.up * 1.3f;
            BloodFx.Instance.Burst(cut, -_facing * 0.5f + _side, color, 34f, dry);
            yield return new WaitForSeconds(0.13f);
            yield return Still($"fx-13-{what}-a-eyes");
            yield return Still($"fx-13-{what}-b-near", cut - _facing * 1f - _side * 0.1f, cut + _side * 0.25f);
            Go();
            for (int i = 0; i < 2; i++) BloodFx.Instance.Burst(cut, -_facing * 0.5f + _side, color, 34f, dry);
            yield return new WaitForSeconds(1.2f);
            Stand(_spot, _facing, 34f);
            yield return Still($"fx-13-{what}-c-floor");
            Vector3 lies = _spot + _facing * 1.8f + _side * 0.7f;
            yield return Still($"fx-13-{what}-d-floor-near", lies - _facing * 0.5f + Vector3.up * 0.55f, lies);
            Go();
        }

        // ------------------------------------------------------------------ how

        // Lets one shot go as a full pull of the weapon would.
        private ArrowProjectile Loose()
        {
            ArrowProjectile shot = null;
            void Take(ArrowProjectile a) => shot = a;
            _ranged.AmmoSource = null;
            _ranged.ManaSource = null;
            _ranged.OnLoosed += Take;
            _ranged.LooseNow(1f);
            _ranged.OnLoosed -= Take;
            return shot;
        }

        // Lets it fly so many metres.
        private static IEnumerator Travelled(Transform flying, float metres)
        {
            Vector3 from = flying.position;
            Time.timeScale = Slowed;
            for (float until = Time.time + 1f; Time.time < until && flying != null && (flying.position - from).magnitude < metres;) yield return null;
        }

        // Waits until it is in something, on the floor or gone, and says where that was.
        private static IEnumerator Stopped(ArrowProjectile shot, Action<Vector3> at)
        {
            Time.timeScale = Slowed;
            for (float until = Time.time + 1.5f; Time.time < until && shot != null && !shot.IsStuck;)
            {
                at(Middle(shot.gameObject));
                yield return null;
            }
            if (shot != null) at(Middle(shot.gameObject));
            Time.timeScale = 1f;
        }

        // The middle of what is drawn of it.
        private static Vector3 Middle(GameObject thing)
        {
            Renderer[] drawn = thing.GetComponentsInChildren<Renderer>();
            if (drawn.Length == 0) return thing.transform.position;
            Bounds all = drawn[0].bounds;
            foreach (Renderer r in drawn) all.Encapsulate(r.bounds);
            return all.center;
        }

        private IEnumerator Learn(PlayerClass who, SkillId skill)
        {
            _caster.ApplyClass(_caster.Roster.Find(who), new[] { skill }, new PerkId[0]);
            Stand(_spot, _facing, 4f);
            yield return new WaitForSeconds(0.8f);
        }

        private void Stand(Vector3 at, Vector3 facing, float pitch)
        {
            var cc = _fighter.GetComponent<CharacterController>();
            cc.enabled = false;
            _fighter.transform.position = new Vector3(at.x, _spot.y, at.z);
            cc.enabled = true;
            _fighter.SetViewAngles(Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg, pitch);
            Physics.SyncTransforms();
        }

        // Someone stands there, still, and faces the player.
        private void Put(BanditAI one, Vector3 at)
        {
            one.gameObject.SetActive(true);
            one.Stagger(30f, one.transform.position, 0f);
            one.transform.SetPositionAndRotation(new Vector3(at.x, _spot.y, at.z), Quaternion.LookRotation(-_facing));
            one.Health.Heal(10000f);
            Physics.SyncTransforms();
        }

        // Finds a torch on a wall with room before it, and stands with it at the back, so that what is pictured has its light on it.
        // Answers a spot on that wall beside the torch, at chest height.
        private Vector3 LitWall()
        {
            foreach ((float wide, float far) in new[] { (1.6f, 7f), (0.8f, 6f), (0.5f, 5.5f) })
                if (LitWall(wide, far, out Vector3 wall)) return wall;
            WeaponShotsDirector.ClearSpot(_fighter.transform, out _spot, out _facing);
            Log("No lit wall with room before it.");
            return _spot - _facing * 1.5f + Vector3.up * 1.6f;
        }

        // With nothing in the way so far to either side of the line of sight and so far along it, metres.
        private bool LitWall(float wide, float far, out Vector3 beside)
        {
            beside = default;
            var rooms = FindFirstObjectByType<ManorNavigator>();
            float floor = _fighter.transform.position.y;
            IEnumerable<Light> torches = FindObjectsByType<Light>(FindObjectsSortMode.None)
                .Where(l => l.type == LightType.Point && l.intensity > 200f).OrderBy(l => (l.transform.position - _fighter.transform.position).sqrMagnitude);
            foreach (Light torch in torches)
            {
                // The street outside is only there to be looked at: it has no floor. The yard is open to it.
                string room = rooms != null ? rooms.RoomName(torch.transform.position) : null;
                if (room == null || room == "Gatehouse") continue;
                for (int k = 0; k < 4; k++)
                {
                    Vector3 way = Quaternion.Euler(0f, k * 90f, 0f) * Vector3.forward, side = Vector3.Cross(Vector3.up, way);
                    if (Free(torch.transform.position, -way, 2f, out RaycastHit wall) || Vector3.Dot(wall.normal, way) < 0.97f) continue;
                    Vector3 spot = new Vector3(wall.point.x, floor, wall.point.z) + way * 1.5f;
                    // Shots go into the bare wall on one side of it.
                    beside = new Vector3(wall.point.x, floor + 1.6f, wall.point.z);
                    bool clear = Bare(beside + side, way) || Bare(beside - side, way);
                    beside += Bare(beside + side, way) ? side : -side;
                    foreach (float high in new[] { 0.35f, 1.2f, 1.9f })
                        foreach (float aside in new[] { -1f, -0.5f, 0f, 0.5f, 1f })
                            clear &= Free(spot + side * aside * wide + Vector3.up * high, way, far, out _);
                    if (!clear) continue;
                    _spot = spot;
                    _facing = way;
                    Log($"By a torch in the {room}, {far} m clear.");
                    return true;
                }
            }
            return false;
        }

        // Nothing stands before the wall there, from it to where the shots at it come from. (A sphere sent along that way would
        // miss what it already touches where it starts.)
        private static bool Bare(Vector3 wall, Vector3 outward) =>
            !Physics.CheckCapsule(wall + outward * 0.45f, wall + outward * WallShotFrom, 0.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        private static bool Free(Vector3 from, Vector3 way, float far, out RaycastHit hit) =>
            !Physics.Raycast(from, way, out hit, far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        private void LateUpdate()
        {
            if (_near == null) return;
            _camera.SetPositionAndRotation(_near.Value.from, Quaternion.LookRotation(_near.Value.at - _near.Value.from));
        }

        // Holds the moment and takes its picture: from the player's eyes, or from a place near by without the player's hands.
        private IEnumerator Still(string name, Vector3? from = null, Vector3 at = default)
        {
            Time.timeScale = 0f;
            if (from != null)
            {
                if (_near == null)
                {
                    _hands.Clear();
                    foreach (Renderer r in _camera.GetComponentsInChildren<Renderer>()) if (r.enabled) _hands.Add(r);
                    foreach (Renderer r in _hands) r.enabled = false;
                }
                _near = (from.Value, at);
            }
            for (int i = 0; i < SettleFrames; i++) yield return null;
            yield return Now(name);
        }

        private IEnumerator Now(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, name + ".png"));
            yield return null;
        }

        // Lets time go on, seen from the player's eyes.
        private void Go()
        {
            if (_near != null)
            {
                _near = null;
                _camera.SetLocalPositionAndRotation(_eyePlace, _eyeTurn);
                foreach (Renderer r in _hands) if (r != null) r.enabled = true;
            }
            Time.timeScale = 1f;
        }

        private void Log(string line)
        {
            _log.AppendLine(line);
            Debug.Log("[Gravelight effect shots] " + line);
        }
    }
}
