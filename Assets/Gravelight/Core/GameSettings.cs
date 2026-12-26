using System;

namespace Gravelight.Core
{
    /// <summary>
    /// The player's settings (pause menu): mouse sensitivity, field of view, master volume, graphics
    /// quality and fullscreen. Values are clamped to safe ranges and stepped by the menu's arrows.
    /// Pure C#; the runtime saves it and applies it to the engine.
    /// <example><code>
    /// var s = new GameSettings();
    /// s.Sensitivity = GameSettings.Step(s.Sensitivity, GameSettings.SensitivityStep, GameSettings.MinSensitivity, GameSettings.MaxSensitivity, +1);
    /// </code></example>
    /// </summary>
    public sealed class GameSettings
    {
        public const float MinSensitivity = 0.25f, MaxSensitivity = 3f, SensitivityStep = 0.05f;
        public const float MinFieldOfView = 70f, MaxFieldOfView = 110f, FieldOfViewStep = 5f;
        public const float VolumeStep = 0.05f;

        /// <summary>Multiplies mouse and stick look speed (1 = the tuned default).</summary>
        public float Sensitivity = 1f;
        /// <summary>Horizontal field of view, degrees, as a 16:9 screen sees it (see <see cref="ViewAngle"/>).</summary>
        public float FieldOfView = 90f;
        /// <summary>Master volume, 0 to 1.</summary>
        public float MasterVolume = 0.8f;
        /// <summary>Graphics quality level index, or -1 to keep the project's default.</summary>
        public int Quality = -1;
        /// <summary>Fullscreen or windowed.</summary>
        public bool Fullscreen = true;

        /// <summary>Pulls every value back into its range (after loading a hand-edited or old save).</summary>
        public void Clamp(int qualityLevels)
        {
            Sensitivity = Clamp(Sensitivity, MinSensitivity, MaxSensitivity, 1f);
            FieldOfView = Clamp(FieldOfView, MinFieldOfView, MaxFieldOfView, 90f);
            MasterVolume = Clamp(MasterVolume, 0f, 1f, 0.8f);
            if (Quality >= qualityLevels) Quality = qualityLevels - 1;
            if (Quality < -1) Quality = -1;
        }

        /// <summary>One arrow press: moves <paramref name="value"/> by <paramref name="step"/> in direction <paramref name="dir"/>, within the range.</summary>
        public static float Step(float value, float step, float min, float max, int dir)
        {
            float next = value + Math.Sign(dir) * step;
            next = (float)Math.Round(next / step) * step;   // stays on the grid even after odd saved values
            return Math.Max(min, Math.Min(max, next));
        }

        /// <summary>The next quality level, wrapping around (<paramref name="current"/> -1 counts as <paramref name="projectDefault"/>).</summary>
        public static int CycleQuality(int current, int projectDefault, int levels, int dir)
        {
            if (levels <= 0) return -1;
            int from = current < 0 ? projectDefault : current;
            return ((from + Math.Sign(dir)) % levels + levels) % levels;
        }

        /// <summary>
        /// True when a fullscreen window is drawn at a size other than the display's own, so it
        /// is being stretched and looks soft. A window, or an unknown display size, is left alone.
        /// </summary>
        public static bool NeedsNativeSize(bool fullscreen, int width, int height, int displayWidth, int displayHeight) =>
            fullscreen && displayWidth > 0 && displayHeight > 0 && (width != displayWidth || height != displayHeight);

        private static float Clamp(float v, float min, float max, float fallback) =>
            float.IsNaN(v) || float.IsInfinity(v) ? fallback : Math.Max(min, Math.Min(max, v));
    }
}
