using System.IO;
using Gravelight.Config;
using Gravelight.Enemies;
using Gravelight.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Gravelight.Game
{
    /// <summary>
    /// Step-1 session glue: locks the cursor, R restarts after death (or any time),
    /// B spawns an extra alerted bandit to test the Overwhelmed rule, F12 saves a
    /// screenshot to production/qa/evidence/, Esc frees the cursor.
    /// </summary>
    public sealed class Step1Session : MonoBehaviour
    {
        [SerializeField] private ArenaConfig _arena;
        [SerializeField] private BanditConfig _banditConfig;
        [SerializeField] private FighterController _player;
        [SerializeField] private Transform _banditParent;
        [SerializeField] private Material _banditMaterial;
        [SerializeField] private Material _steelMaterial;
        [SerializeField] private ManorNavigator _navigator;
        [SerializeField] private Vector3[] _extraSpawns = new Vector3[0];

        private int _extraSpawnIndex;

        /// <summary>Lock the cursor on start and on a left click. Off while a menu (stash, summary) needs the mouse.</summary>
        public bool AutoLockCursor { get; set; } = true;

        /// <summary>R restarts the scene. Off when the raid layer owns the flow (a restart would dodge the death penalty).</summary>
        public bool AllowRestart { get; set; } = true;

        /// <summary>Wires dependencies (used by ArenaBuilder).</summary>
        public void Configure(ArenaConfig arena, BanditConfig bandit, FighterController player, Transform banditParent,
            Material banditMaterial, Material steelMaterial)
        {
            _arena = arena;
            _banditConfig = bandit;
            _player = player;
            _banditParent = banditParent;
            _banditMaterial = banditMaterial;
            _steelMaterial = steelMaterial;
        }

        /// <summary>Gives extra bandits a room-and-door map (manor).</summary>
        public void SetNavigator(ManorNavigator navigator) => _navigator = navigator;

        /// <summary>Overrides ArenaConfig.ExtraBanditSpawns (manor).</summary>
        public void SetExtraSpawns(Vector3[] spawns) => _extraSpawns = spawns ?? new Vector3[0];

        /// <summary>Absolute path of production/qa/evidence/ (editor: next to Assets/).</summary>
        public static string EvidenceDirectory =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "production", "qa", "evidence"));

        /// <summary>Spawns an alerted bandit at the next ExtraBanditSpawns point.</summary>
        public BanditAI SpawnExtraBandit()
        {
            Vector3[] spawns = _extraSpawns != null && _extraSpawns.Length > 0 ? _extraSpawns
                : _arena != null ? _arena.ExtraBanditSpawns : null;
            if (_arena == null || spawns == null || spawns.Length == 0) return null;
            Vector3 pos = spawns[_extraSpawnIndex % spawns.Length];
            _extraSpawnIndex++;
            return ArenaBuilder.SpawnBandit(_banditConfig, _arena, _player, pos, _banditParent, _banditMaterial, _steelMaterial, true, _navigator);
        }

        /// <summary>Saves a screenshot to the evidence folder; returns its path.</summary>
        public static string CaptureEvidence(string name)
        {
            Directory.CreateDirectory(EvidenceDirectory);
            string path = Path.Combine(EvidenceDirectory, name.EndsWith(".png") ? name : name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log($"[Gravelight] Screenshot -> {path}");
            return path;
        }

        private void Start()
        {
            if (!Application.isBatchMode && AutoLockCursor) LockCursor(true);
        }

        private void Update()
        {
            if (_player == null) return;
            FighterInputFrame input = _player.LastInput;

            if (AllowRestart && input.RestartPressed) Restart();
            if (input.SpawnBanditPressed) SpawnExtraBandit();
            if (input.ScreenshotPressed) CaptureEvidence($"step1-manual-{System.DateTime.Now:yyyyMMdd-HHmmss}");

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) LockCursor(false);
            else if (AutoLockCursor && mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) LockCursor(true);
        }

        /// <summary>Locks (gameplay) or frees (menus) the mouse cursor.</summary>
        public static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private static void Restart()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else Debug.LogWarning("[Gravelight] Restart needs the scene in Build Settings (Gravelight > Build Step 1 Greybox adds it).");
        }
    }
}
