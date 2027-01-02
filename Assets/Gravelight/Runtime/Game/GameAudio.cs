using System.Collections.Generic;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using Gravelight.Raid;
using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Build step 6 sound: plays the <see cref="AudioConfig"/> clips for what happens in a raid
    /// (swings, hits, blocks, footsteps, enemies noticing the player, cultist bolts, ghoul
    /// grabs, loot, chests), runs the ambience (torch crackle, distant drips) and fades the hub's
    /// tavern music in on the stash screens and out in a raid.
    /// One-shots come from a fixed pool of 3D sources, so nothing is allocated per frame.
    /// </summary>
    public sealed class GameAudio : MonoBehaviour
    {
        private const int PoolSize = 16;

        [SerializeField] private AudioConfig _config;
        [SerializeField] private FighterController _player;

        private readonly AudioSource[] _pool = new AudioSource[PoolSize];
        private readonly Dictionary<BanditAI, bool> _aware = new Dictionary<BanditAI, bool>();
        private LockedChest[] _chests = new LockedChest[0];
        private bool[] _chestOpen = new bool[0];
        private int _next;
        private FootstepCadence _steps;
        private Vector3 _lastPosition;
        private CharacterController _controller;
        private bool _wasGrabbed;
        private float _dripTimer;
        private LongswordAttack _sword;
        private RaidSession _raid;
        private LockpickMinigame _lockpick;
        private Gravelight.Loot.LootMinigameHost _games;
        private AudioSource _music;

        /// <summary>One-shots played so far (for tests).</summary>
        public int Played { get; private set; }
        /// <summary>The last clip played (for tests).</summary>
        public AudioClip LastClip { get; private set; }
        /// <summary>The hub music's looping source, or null when the config has no music.</summary>
        public AudioSource Music => _music;
        /// <summary>True while the hub screens are up (the stash phase): the music fades in.</summary>
        public bool InHub => _raid != null && _raid.CurrentPhase == RaidSession.Phase.Stash;

        /// <summary>Sets the clips and the player to listen to; call before Start.</summary>
        public void Configure(AudioConfig config, FighterController player)
        {
            _config = config;
            _player = player;
        }

        private void Start()
        {
            if (_config == null || _player == null)
            {
                enabled = false;
                return;
            }
            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject("Sfx" + i);
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 1f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 1.5f;
                s.maxDistance = 28f;
                _pool[i] = s;
            }

            _steps = new FootstepCadence(_config.StrideMetres);
            _controller = _player.GetComponent<CharacterController>();
            _lastPosition = _player.transform.position;
            _sword = _player.Sword;
            if (_sword != null)
            {
                _sword.OnSwingStarted += HandleSwing;
                _sword.OnHitLanded += HandleHitLanded;
            }
            _player.OnHitReceived += HandleHitReceived;
            EnemyBolt.Launched += HandleBolt;
            _raid = FindFirstObjectByType<RaidSession>();
            if (_raid != null)
            {
                _raid.BellsTolled += HandleBells;
                _raid.Taken += HandleTaken;
                _raid.PutDown += HandlePutDown;
                _raid.Uncovered += HandleUncovered;
                _raid.Dressed += HandleDressed;
            }
            UI.MenuKit.Touched += HandleMenuTouched;
            _chests = FindObjectsByType<LockedChest>(FindObjectsSortMode.None);
            _chestOpen = new bool[_chests.Length];
            for (int i = 0; i < _chests.Length; i++) _chestOpen[i] = _chests[i].IsOpen;

            _music = Loop("Music", _config.HubMusic, 0f, transform, 0f, 1f);
            if (_music != null) _music.ignoreListenerPause = true;   // keeps playing under the pause menu
            foreach (TorchFlicker torch in FindObjectsByType<TorchFlicker>(FindObjectsSortMode.None))
            {
                if (!torch.Crackles) continue;   // candles and lanterns flicker silently
                AudioSource crackle = Loop("Crackle", _config.TorchCrackle, _config.TorchVolume, torch.transform, 1f, _config.TorchHearingRange);
                if (crackle != null) crackle.time = Random.value * crackle.clip.length;   // out of step
            }
            _dripTimer = Random.Range(_config.DripInterval.x, _config.DripInterval.y);
        }

        private void HandleMenuTouched(bool pressed)
        {
            Camera eye = Camera.main;      // where the ears are
            if (eye != null) Play(pressed ? _config.DialClick : _config.DialTick, eye.transform.position, _config.MenuVolume * (pressed ? 1f : 0.5f), pressed ? 1f : 1.25f);
        }

        // The raid makes its minigames when it starts, and that may be after this has: so they are looked for until they are there.
        private void ListenToMinigames()
        {
            if (_games != null || _raid == null || _raid.LootHost == null) return;
            _games = _raid.LootHost;
            _games.SoundRequested += HandleMinigameSound;
            if (!_raid.TryGetComponent(out _lockpick)) return;
            _lockpick.TensionStarted += HandleLockClick;
            _lockpick.Straining += HandlePickStrain;
            _lockpick.PickSnapped += HandlePickSnap;
        }

        private void OnDestroy()
        {
            EnemyBolt.Launched -= HandleBolt;
            if (_raid != null)
            {
                _raid.BellsTolled -= HandleBells;
                _raid.Taken -= HandleTaken;
                _raid.PutDown -= HandlePutDown;
                _raid.Uncovered -= HandleUncovered;
                _raid.Dressed -= HandleDressed;
            }
            UI.MenuKit.Touched -= HandleMenuTouched;
            if (_games != null) _games.SoundRequested -= HandleMinigameSound;
            if (_lockpick != null)
            {
                _lockpick.TensionStarted -= HandleLockClick;
                _lockpick.Straining -= HandlePickStrain;
                _lockpick.PickSnapped -= HandlePickSnap;
            }
            if (_sword != null)
            {
                _sword.OnSwingStarted -= HandleSwing;
                _sword.OnHitLanded -= HandleHitLanded;
            }
            if (_player != null)
            {
                _player.OnHitReceived -= HandleHitReceived;
            }
        }

        private void Update()
        {
            ListenToMinigames();
            if (_music != null)
            {
                float target = InHub ? _config.MusicVolume : 0f;
                float rate = _config.MusicVolume / Mathf.Max(0.05f, _config.MusicFadeSeconds);
                _music.volume = Mathf.MoveTowards(_music.volume, target, rate * Time.unscaledDeltaTime);
            }

            Vector3 p = _player.transform.position;
            Vector3 moved = p - _lastPosition;
            moved.y = 0f;
            _lastPosition = p;
            bool grounded = _controller == null || _controller.isGrounded;
            if (!_player.IsDead && _config.Footsteps.Length > 0 && _steps.Advance(moved.magnitude, grounded))
            {
                float heavy = Mathf.Clamp01((_player.Outfit.Heard - 1f) / _config.ArmourLoudAt);
                Play(Of(_config.ArmourSteps, _player.Outfit.Heaviest), p + Vector3.up * 0.8f, _config.ArmourStepVolume * heavy, Random.Range(0.92f, 1.08f));
                Play(_config.Footsteps[Random.Range(0, _config.Footsteps.Length)], p, _config.FootstepVolume, Random.Range(0.9f, 1.1f));
            }

            if (_player.IsGrabbed && !_wasGrabbed) Play(_config.GhoulScreech, p, _config.EnemyVolume);
            _wasGrabbed = _player.IsGrabbed;

            // Enemies noticing the player: hounds growl, ghouls shriek.
            IReadOnlyList<BanditAI> living = BanditAI.Living;
            for (int i = 0; i < living.Count; i++)
            {
                BanditAI b = living[i];
                if (b == null) continue;
                _aware.TryGetValue(b, out bool was);
                if (b.IsAware && !was && b.Config != null)
                {
                    if (b.Config.Kind == EnemyKind.Hound) Play(_config.HoundGrowl, b.transform.position, _config.EnemyVolume);
                    else if (b.Config.Kind == EnemyKind.Ghoul) Play(_config.GhoulScreech, b.transform.position, _config.EnemyVolume, 0.85f);
                }
                _aware[b] = b.IsAware;
            }

            for (int i = 0; i < _chests.Length; i++)
            {
                if (_chests[i] == null || _chestOpen[i] || !_chests[i].IsOpen) continue;
                _chestOpen[i] = true;
                Play(_config.LockOpen, _chests[i].transform.position, _config.LootVolume);
            }

            _dripTimer -= Time.deltaTime;
            if (_dripTimer <= 0f)
            {
                _dripTimer = Random.Range(_config.DripInterval.x, _config.DripInterval.y);
                Vector2 off = Random.insideUnitCircle * 9f;
                Play(_config.Drip, p + new Vector3(off.x, 3.5f, off.y), _config.DripVolume, Random.Range(0.8f, 1.2f));
            }
        }

        private void HandleSwing(int step) => Play(_config.Swing, _player.transform.position + Vector3.up * 1.4f, _config.CombatVolume * 0.6f, Random.Range(0.92f, 1.08f));

        private void HandleHitLanded(IDamageable target, DamageResult result)
        {
            Vector3 at = target is Component c ? c.transform.position + Vector3.up * 1.2f : _player.transform.position;
            Play(result.Outcome == HitOutcome.Blocked ? _config.BlockClang : _config.HitFlesh, at, _config.CombatVolume);
        }

        private void HandleHitReceived(DamageResult result)
        {
            AudioClip armour = Of(_config.ArmourStruck, _player.StruckArmour), open = armour != null ? armour : _config.HitFlesh;
            Play(result.Outcome == HitOutcome.Blocked ? _config.BlockClang : open, _player.transform.position + Vector3.up, _config.CombatVolume, armour != null ? Random.Range(0.94f, 1.06f) : 1f);
        }

        // The one among these for leather, mail or plate, if there is one.
        private static AudioClip Of(AudioClip[] clips, ArmourWeight? made) => made != null && (int)made < clips.Length ? clips[(int)made] : null;

        // Between raids as well, and there the ears are not where the player is.
        private void HandleDressed(string itemId)
        {
            Camera eye = Camera.main;
            if (eye != null) Play(Of(_config.ArmourPutOn, _raid.WeightOf(itemId)), eye.transform.position, _config.LootVolume, Random.Range(0.95f, 1.05f));
        }

        private void HandleTaken(string itemId)
        {
            if (itemId == LootBox.Coins) Play(_config.Coins, _player.transform.position, _config.LootVolume);
            else Play(_config.BagRustle, LockPoint, _config.LootVolume, Random.Range(0.94f, 1.08f));
        }

        private void HandlePutDown(string itemId) => Play(_config.BagRustle, LockPoint, _config.LootVolume, Random.Range(0.8f, 0.88f));

        private void HandleUncovered(string itemId) => Play(_config.FindShows, LockPoint, _config.LootVolume * 0.6f, Random.Range(0.92f, 1.1f));

        private void HandleBolt(Vector3 from) => Play(_config.BoltCast, from, _config.EnemyVolume);

        // Lockpicking sounds come from right in front of the player.
        private Vector3 LockPoint => _player.transform.position + _player.transform.forward * 0.6f + Vector3.up * 1.2f;
        private void HandleLockClick() => Play(_config.LockClick, LockPoint, _config.LockpickVolume, Random.Range(0.95f, 1.05f));
        private void HandlePickStrain() => Play(_config.PickStrain, LockPoint, _config.LockpickVolume * 0.8f, Random.Range(0.9f, 1.1f));
        private void HandlePickSnap() => Play(_config.PickSnap, LockPoint, _config.LockpickVolume);

        // A loot minigame's sounds, also right in front of the player.
        private void HandleMinigameSound(Gravelight.Loot.MinigameSound sound)
        {
            switch (sound)
            {
                case Gravelight.Loot.MinigameSound.DialTick: Play(_config.DialTick, LockPoint, _config.DialVolume * 0.5f, Random.Range(0.94f, 1.06f)); break;
                case Gravelight.Loot.MinigameSound.DialClick: Play(_config.DialClick, LockPoint, _config.DialVolume, Random.Range(0.97f, 1.03f)); break;
                case Gravelight.Loot.MinigameSound.Set: Play(_config.LockOpen, LockPoint, _config.DialVolume); break;
                case Gravelight.Loot.MinigameSound.Reset: Play(_config.DialReset, LockPoint, _config.DialVolume); break;
                case Gravelight.Loot.MinigameSound.TautCord: Play(_config.TautCord, LockPoint, _config.TrapVolume, Random.Range(0.94f, 1.08f)); break;
                case Gravelight.Loot.MinigameSound.SlackCord: Play(_config.SlackCord, LockPoint, _config.TrapVolume); break;
                case Gravelight.Loot.MinigameSound.Snip: Play(_config.Snip, LockPoint, _config.TrapVolume); break;
                case Gravelight.Loot.MinigameSound.MatchLit: Play(_config.MatchLit, LockPoint, _config.TrapVolume); break;
                case Gravelight.Loot.MinigameSound.MatchBurns: Play(_config.MatchBurns, LockPoint, _config.TrapVolume * 0.45f, Random.Range(0.92f, 1.08f)); break;
                case Gravelight.Loot.MinigameSound.CoverFalls: Play(_config.DialReset, LockPoint, _config.TrapVolume, 1.35f); break;
                case Gravelight.Loot.MinigameSound.Bang: Play(_config.Bang, LockPoint, 1f); break;
                case Gravelight.Loot.MinigameSound.LidRises: Play(_config.LidRises, LockPoint, _config.TrapVolume); break;
                case Gravelight.Loot.MinigameSound.HandSlides: Play(_config.HandSlides, LockPoint, _config.LatchVolume * 0.35f, Random.Range(0.85f, 1.15f)); break;
                case Gravelight.Loot.MinigameSound.PressSolid: Play(_config.PressSolid, LockPoint, _config.LatchVolume, Random.Range(0.94f, 1.04f)); break;
                case Gravelight.Loot.MinigameSound.PressGives: Play(_config.PressGives, LockPoint, _config.LatchVolume, Random.Range(0.94f, 1.06f)); break;
                case Gravelight.Loot.MinigameSound.PressLoose: Play(_config.PressLoose, LockPoint, _config.LatchVolume, Random.Range(0.96f, 1.05f)); break;
                case Gravelight.Loot.MinigameSound.CatchSprings: Play(_config.CatchSprings, LockPoint, _config.LatchVolume); break;
                case Gravelight.Loot.MinigameSound.SwingsOpen: Play(_config.LidRises, LockPoint, _config.LatchVolume, 0.8f); break;
                case Gravelight.Loot.MinigameSound.StonesSlide: Play(_config.StonesSlide, LockPoint, _config.LatchVolume); break;
                case Gravelight.Loot.MinigameSound.Rune1:
                case Gravelight.Loot.MinigameSound.Rune2:
                case Gravelight.Loot.MinigameSound.Rune3:
                case Gravelight.Loot.MinigameSound.Rune4:
                case Gravelight.Loot.MinigameSound.Rune5:
                case Gravelight.Loot.MinigameSound.Rune6:
                {
                    int rune = sound - Gravelight.Loot.MinigameSound.Rune1;
                    float note = rune < _config.RuneNotes.Length ? _config.RuneNotes[rune] : 2f * rune;
                    Play(_config.RuneTone, LockPoint, _config.WardVolume, Mathf.Pow(2f, note / 12f));
                    break;
                }
                case Gravelight.Loot.MinigameSound.WardBreaks: Play(_config.WardBreaks, LockPoint, _config.WardVolume); break;
                case Gravelight.Loot.MinigameSound.WardFlares: Play(_config.WardFlares, LockPoint, 1f); break;
                case Gravelight.Loot.MinigameSound.Skull1:
                case Gravelight.Loot.MinigameSound.Skull2:
                case Gravelight.Loot.MinigameSound.Skull3:
                case Gravelight.Loot.MinigameSound.Skull4:
                {
                    int skull = sound - Gravelight.Loot.MinigameSound.Skull1;
                    if (_config.SkullWhispers != null && skull < _config.SkullWhispers.Length) Play(_config.SkullWhispers[skull], LockPoint, _config.SkullsVolume, Random.Range(0.96f, 1.04f));
                    break;
                }
                case Gravelight.Loot.MinigameSound.CandleSet: Play(_config.CandleSet, LockPoint, _config.SkullsVolume, Random.Range(0.96f, 1.04f)); break;
                case Gravelight.Loot.MinigameSound.FlameLeaps: Play(_config.FlameLeaps, LockPoint, _config.SkullsVolume); break;
                case Gravelight.Loot.MinigameSound.FlameDies: Play(_config.FlameDies, LockPoint, _config.SkullsVolume); break;
                case Gravelight.Loot.MinigameSound.WinchTicks: Play(_config.WinchTicks, LockPoint, _config.WinchVolume * 0.6f, Random.Range(0.95f, 1.05f)); break;
                case Gravelight.Loot.MinigameSound.WinchHauls: Play(_config.WinchHauls, LockPoint, _config.WinchVolume, Random.Range(0.96f, 1.04f)); break;
                case Gravelight.Loot.MinigameSound.WinchSlips: Play(_config.WinchSlips, LockPoint, _config.WinchVolume, Random.Range(0.97f, 1.03f)); break;
                case Gravelight.Loot.MinigameSound.GateUp: Play(_config.GateUp, LockPoint, _config.WinchVolume); break;
                case Gravelight.Loot.MinigameSound.BoxTurns: Play(_config.BoxTurns, LockPoint, _config.BoxVolume, Random.Range(0.94f, 1.06f)); break;
                case Gravelight.Loot.MinigameSound.BoxSun: Play(_config.BoxSun, LockPoint, _config.BoxVolume); break;
                case Gravelight.Loot.MinigameSound.BoxOpens: Play(_config.BoxOpens, LockPoint, _config.BoxVolume); break;
                case Gravelight.Loot.MinigameSound.JarTaken: Play(_config.JarTaken, LockPoint, _config.SealVolume, Random.Range(0.9f, 1.12f)); break;
                case Gravelight.Loot.MinigameSound.JarPours: Play(_config.JarPours, LockPoint, _config.SealVolume, Random.Range(0.92f, 1.08f)); break;
                case Gravelight.Loot.MinigameSound.SealDrinks: Play(_config.SealDrinks, LockPoint, _config.SealVolume); break;
                case Gravelight.Loot.MinigameSound.SealBreaks: Play(_config.SealBreaks, LockPoint, _config.SealVolume); break;
                case Gravelight.Loot.MinigameSound.SealFumes: Play(_config.SealFumes, LockPoint, _config.SealVolume); break;
                case Gravelight.Loot.MinigameSound.RelicHisses: Play(_config.RelicHisses, LockPoint, _config.RelicVolume); break;
                case Gravelight.Loot.MinigameSound.RelicWakes: Play(_config.RelicWakes, LockPoint, _config.RelicVolume); break;
                case Gravelight.Loot.MinigameSound.RelicBeats: Play(_config.RelicBeats, LockPoint, _config.RelicVolume, Random.Range(0.96f, 1.04f)); break;
                case Gravelight.Loot.MinigameSound.RelicWrithes: Play(_config.RelicWrithes, LockPoint, _config.RelicVolume, Random.Range(0.86f, 1.1f)); break;
                case Gravelight.Loot.MinigameSound.RelicYields: Play(_config.RelicYields, LockPoint, _config.RelicVolume); break;
                case Gravelight.Loot.MinigameSound.RelicFalls: Play(_config.RelicFalls, LockPoint, _config.RelicVolume, Random.Range(0.95f, 1.05f)); break;
                case Gravelight.Loot.MinigameSound.PurseSwings: Play(_config.PurseSwings, LockPoint, _config.PurseVolume, Random.Range(0.92f, 1.08f)); break;
                case Gravelight.Loot.MinigameSound.SleeperBreathes: Play(_config.SleeperBreathes, LockPoint, _config.PurseVolume, Random.Range(0.95f, 1.05f)); break;
                case Gravelight.Loot.MinigameSound.PurseCaught: Play(_config.PurseCaught, LockPoint, _config.PurseVolume); break;
                case Gravelight.Loot.MinigameSound.PurseCut: Play(_config.PurseCut, LockPoint, _config.PurseVolume); break;
                case Gravelight.Loot.MinigameSound.PurseMissed: Play(_config.PurseMissed, LockPoint, _config.PurseVolume); break;
            }
        }

        // The bells sound everywhere (2D), not from one spot.
        private void HandleBells()
        {
            if (_config.Bell == null) return;
            AudioSource s = _pool[_next];
            _next = (_next + 1) % PoolSize;
            s.spatialBlend = 0f;
            s.pitch = 1f;
            s.clip = _config.Bell;
            s.volume = _config.BellVolume;
            s.Play();
            Played++;
            LastClip = _config.Bell;
        }

        /// <summary>Plays a one-shot at a point from the pool.</summary>
        public void Play(AudioClip clip, Vector3 at, float volume, float pitch = 1f)
        {
            if (clip == null || !enabled) return;
            AudioSource s = _pool[_next];
            _next = (_next + 1) % PoolSize;
            s.spatialBlend = 1f;
            s.transform.position = at;
            s.pitch = pitch;
            s.clip = clip;
            s.volume = volume;
            s.Play();
            Played++;
            LastClip = clip;
        }

        private static AudioSource Loop(string name, AudioClip clip, float volume, Transform parent, float spatial, float range)
        {
            if (clip == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.volume = volume;
            s.spatialBlend = spatial;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1f;
            s.maxDistance = range;
            s.Play();
            return s;
        }
    }
}
