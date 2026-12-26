using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Raid;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

namespace Gravelight.DebugTools
{
    /// <summary>
    /// Build step 6 evidence: stands the player at fixed views around the manor with time paused
    /// (torches, fog and enemies frozen in place) and saves a screenshot of each.
    /// Starts only when asked: <c>--look-tour &lt;dir&gt;</c>, or "Gravelight > Play Look Tour (Capture Evidence)".
    /// <c>--look-map &lt;scene&gt;</c> goes to another map first, <c>--look-views "name:x,y,z,yaw,pitch;…"</c> (y is that of
    /// the eyes) takes these views in place of the manor's, without the player's hands and the display, and
    /// <c>--torch-color r,g,b</c> shows them with another colour of torchlight, to compare; <c>--shadow-blur x</c>, with edges of
    /// shadows that are at least so soft (0..1). <c>--memory-list &lt;file&gt;</c> writes down at the end what the graphics card is
    /// given to hold, the largest first.
    /// </summary>
    public sealed class LookTourDirector : MonoBehaviour
    {
        /// <summary>EditorPrefs key holding the evidence directory for a requested run.</summary>
        public const string EditorRequestKey = "Gravelight.LookTour.EvidenceDir";
        /// <summary>EditorPrefs key: quit the editor when the tour ends.</summary>
        public const string EditorExitKey = "Gravelight.LookTour.ExitEditor";

        private static readonly (string name, Vector3 at, float yaw, float pitch)[] Views =
        {
            ("step6-01-gatehouse", new Vector3(0f, 0f, -40f), 0f, -4f),
            ("step6-02-great-hall", new Vector3(-9f, 0f, -28f), 25f, -6f),
            ("step6-03-portrait-gallery", new Vector3(14f, 0f, -22f), 90f, -2f),
            ("step6-04-library", new Vector3(14f, 0f, -15f), 60f, -2f),
            ("step6-05-crypt", new Vector3(-29f, 0f, -12f), 45f, -4f),
            ("step6-06-chapel", new Vector3(0f, 0f, -4.5f), 0f, -2f),
            ("step6-07-treasury", new Vector3(14f, 0f, 0f), 45f, -4f),
            ("step6-08-servants-wing", new Vector3(-14f, 0f, -24f), -80f, -4f),
            ("step6-09-hound-model", new Vector3(1.0f, 0f, -36.2f), 17f, 18f),
            ("step6-10-safe-model", new Vector3(20.8f, 0f, -21.2f), -18f, 18f),   // in the portrait gallery now
            ("step7-07-postern-door", new Vector3(16.5f, 0f, -6.5f), -20f, 4f),
            // Step 32: looking up at each room's ceiling.
            ("step32-ceiling-great-hall", new Vector3(-9f, 0f, -28f), 30f, -32f),
            ("step32-ceiling-portrait-gallery", new Vector3(14f, 0f, -22f), 90f, -30f),
            ("step32-ceiling-library", new Vector3(14f, 0f, -15f), 60f, -32f),
            ("step32-ceiling-servants-wing", new Vector3(-14f, 0f, -24f), -80f, -32f),
            ("step32-ceiling-crypt", new Vector3(-29f, 0f, -12f), 45f, -30f),
            ("step32-ceiling-chapel", new Vector3(-4f, 0f, -3f), 30f, -38f),
            ("step32-ceiling-treasury", new Vector3(14f, 0f, 0f), 45f, -32f),
            // The city beyond the yard (2026-12-08): through the gate, along the wall, up at the roofs.
            ("city-01-street-gate", new Vector3(0f, 0f, -37f), 180f, -2f),
            ("city-02-yard-wall", new Vector3(3f, 0f, -38f), 225f, -12f),
            ("city-03-rooftops", new Vector3(-3f, 0f, -38f), 145f, -18f),
            ("city-04-manor-from-yard", new Vector3(-2f, 0f, -41.5f), 10f, -16f),
        };

        private readonly StringBuilder _log = new StringBuilder();
        private string _dir;
        private bool _exitEditor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string dir = Arg("--look-tour");
            bool exitEditor = false;
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(dir) && UnityEditor.EditorPrefs.HasKey(EditorRequestKey))
            {
                dir = UnityEditor.EditorPrefs.GetString(EditorRequestKey);
                exitEditor = UnityEditor.EditorPrefs.GetBool(EditorExitKey, false);
                UnityEditor.EditorPrefs.DeleteKey(EditorRequestKey);
                UnityEditor.EditorPrefs.DeleteKey(EditorExitKey);
            }
#endif
            if (string.IsNullOrEmpty(dir)) return;
            var director = new GameObject(nameof(LookTourDirector)).AddComponent<LookTourDirector>();
            director._dir = dir;
            director._exitEditor = exitEditor;
        }

        private static string Arg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }

        // "1,0.72,0.45" and the like: the numbers in a list, or none when one of them is not a number.
        private static float[] Numbers(string list)
        {
            string[] parts = (list ?? "").Split(',');
            var numbers = new float[parts.Length];
            for (int i = 0; i < parts.Length; i++)
                if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[i])) return Array.Empty<float>();
            return numbers;
        }

        // The views asked for on the command line, or the manor's own. A person's eyes are at the height given.
        private static (string name, Vector3 at, float yaw, float pitch)[] ViewsWanted(FighterController fighter)
        {
            string asked = Arg("--look-views");
            if (string.IsNullOrEmpty(asked)) return Views;
            float eyes = fighter.Eyes != null ? fighter.Eyes.position.y - fighter.transform.position.y : 1.7f;
            return (from view in asked.Split(';')
                    let named = view.Split(':')
                    where named.Length == 2
                    let n = Numbers(named[1])
                    where n.Length == 5
                    select (named[0].Trim(), new Vector3(n[0], n[1] - eyes, n[2]), n[3], n[4])).ToArray();
        }

        private IEnumerator Start()
        {
            // Another map than the one the game starts in: go there first, keeping this object.
            string map = Arg("--look-map");
            if (!string.IsNullOrEmpty(map) && SceneManager.GetActiveScene().name != map)
            {
                DontDestroyOnLoad(gameObject);
                SceneManager.LoadScene(map);
                yield return null;
                yield return null;
            }
            var fighter = FindFirstObjectByType<FighterController>();
            var raid = FindFirstObjectByType<RaidSession>();
            if (fighter == null || raid == null)
            {
                Debug.LogError("[Gravelight] Look tour: open AshfordManorGreybox first.");
                Finish();
                yield break;
            }
            Directory.CreateDirectory(_dir);
            Log($"Look tour started {DateTime.Now:yyyy-MM-dd HH:mm:ss}, Unity {Application.unityVersion}");
            var input = new ScriptedFighterInput();
            fighter.SetInput(input);
            raid.BeginEphemeralRaid();
            fighter.SetInput(input);
            // Nobody reacts while the views are taken (vanishing would tint the screen).
            foreach (Enemies.BanditAI b in FindObjectsByType<Enemies.BanditAI>(FindObjectsSortMode.None)) b.enabled = false;
            float[] colour = Numbers(Arg("--torch-color"));
            if (colour.Length == 3)
                foreach (TorchFlicker fire in FindObjectsByType<TorchFlicker>(FindObjectsSortMode.None))
                    if (fire.transform.parent.name.StartsWith("Torch") && fire.TryGetComponent(out Light light)) light.color = new Color(colour[0], colour[1], colour[2]);
            float[] blur = Numbers(Arg("--shadow-blur"));
            if (blur.Length == 1)
                foreach (HDAdditionalLightData light in FindObjectsByType<HDAdditionalLightData>(FindObjectsSortMode.None)) light.minFilterSize = blur[0];
            yield return new WaitForSeconds(1f);
            bool asked = !string.IsNullOrEmpty(Arg("--look-views"));
            if (asked)
            {
                // Nobody walks, falls or is pushed out of anything: the eyes stay just where they are put.
                fighter.enabled = false;
                foreach (Renderer hand in fighter.GetComponentsInChildren<Renderer>()) hand.enabled = false;
                foreach (Canvas display in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) display.enabled = false;
            }

            // GRAVELIGHT_TOUR_FILTER=city takes only the views whose names contain it (quicker iteration).
            string filter = Environment.GetEnvironmentVariable("GRAVELIGHT_TOUR_FILTER");
            foreach (var view in ViewsWanted(fighter))
            {
                if (!string.IsNullOrEmpty(filter) && !view.name.Contains(filter)) continue;
                var cc = fighter.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                fighter.transform.position = view.at;
                if (cc != null) cc.enabled = !asked;
                fighter.SetViewAngles(view.yaw, view.pitch);
                Time.timeScale = 1f;
                // Let the volumetric fog and exposure settle at the new spot, then freeze.
                yield return new WaitForSecondsRealtime(1.2f);
                Time.timeScale = 0f;
                yield return new WaitForSecondsRealtime(0.2f);
                yield return Shot(view.name);
            }
            Time.timeScale = 1f;
            if (!string.IsNullOrEmpty(Arg("--memory-list"))) File.WriteAllText(Arg("--memory-list"), Held());
            File.WriteAllText(Path.Combine(_dir, "step6-look-tour-log.txt"), _log.ToString());
            yield return new WaitForSecondsRealtime(0.5f);
            Finish();
        }

        // Every picture, every surface that is drawn on and every shape there is just now, by its size on the graphics card. A finished
        // game does not tell these itself, so they are reckoned from their measures.
        private static string Held()
        {
            var held = new System.Collections.Generic.List<(double size, string what)>();
            foreach (Texture t in Resources.FindObjectsOfTypeAll<Texture>())
            {
                int sides = t.dimension == UnityEngine.Rendering.TextureDimension.Cube || t.dimension == UnityEngine.Rendering.TextureDimension.CubeArray ? 6 : 1;
                int layers = t is RenderTexture drawn ? drawn.volumeDepth : t is Texture2DArray array ? array.depth : t is Texture3D solid ? solid.depth : t is CubemapArray cubes ? cubes.cubemapCount : 1;
                double size = 0;
                for (int m = 0; m < Mathf.Max(1, t.mipmapCount); m++)
                    size += GraphicsFormatUtility.ComputeMipmapSize(Mathf.Max(1, t.width >> m), Mathf.Max(1, t.height >> m), t.graphicsFormat);
                size *= sides * Mathf.Max(1, layers);
                if (t is RenderTexture r)
                {
                    size *= Mathf.Max(1, r.antiAliasing);
                    if (r.depthStencilFormat != GraphicsFormat.None) size += 4.0 * r.width * r.height * Mathf.Max(1, layers) * sides;
                }
                held.Add((size, $"{t.GetType().Name} {t.width}x{t.height}x{layers * sides} {t.graphicsFormat} {t.name}"));
            }
            foreach (Mesh m in Resources.FindObjectsOfTypeAll<Mesh>())
            {
                double size = 0;
                for (int s = 0; s < m.vertexBufferCount; s++) size += (double)m.vertexCount * m.GetVertexBufferStride(s);
                for (int p = 0; p < m.subMeshCount; p++) size += (double)m.GetIndexCount(p) * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16 ? 2 : 4);
                held.Add((size, $"Mesh {m.vertexCount} corners {m.name}"));
            }
            var text = new StringBuilder();
            foreach (var kind in held.GroupBy(h => h.what.Split(' ')[0]).OrderByDescending(k => k.Sum(h => h.size)))
                text.AppendLine($"{kind.Sum(h => h.size) / 1048576.0,9:F1} MB  {kind.Key}, {kind.Count()} of them");
            text.AppendLine();
            foreach ((double size, string what) in held.OrderByDescending(h => h.size)) text.AppendLine($"{size / 1048576.0,9:F2} MB  {what}");
            return text.ToString();
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, name + ".png"));
            Log($"Screenshot {name}.png");
            yield return new WaitForSecondsRealtime(0.2f);
        }

        private void Log(string line)
        {
            _log.AppendLine(line);
            Debug.Log("[Gravelight look tour] " + line);
        }

        private void Finish()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            if (_exitEditor) UnityEditor.EditorApplication.Exit(0);
            else UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
