using System;
using Gravelight.Core;
using Gravelight.Player;
using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Saves the player's <see cref="GameSettings"/> in PlayerPrefs and applies them to the engine
    /// (look speed, field of view, volume, quality, fullscreen). Reads and writes never throw: a
    /// missing or blocked store just gives the defaults. Main thread only.
    /// </summary>
    public static class SettingsStore
    {
        private const string Prefix = "Gravelight.Settings.";

        /// <summary>The saved settings, or the defaults.</summary>
        public static GameSettings Load()
        {
            var s = new GameSettings();
            try
            {
                s.Sensitivity = PlayerPrefs.GetFloat(Prefix + "Sensitivity", s.Sensitivity);
                s.FieldOfView = PlayerPrefs.GetFloat(Prefix + "HorizontalFieldOfView", s.FieldOfView);
                s.MasterVolume = PlayerPrefs.GetFloat(Prefix + "MasterVolume", s.MasterVolume);
                s.Quality = PlayerPrefs.GetInt(Prefix + "Quality", s.Quality);
                s.Fullscreen = PlayerPrefs.GetInt(Prefix + "Fullscreen", s.Fullscreen ? 1 : 0) == 1;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Gravelight] Could not read settings, using defaults: {e.Message}");
            }
            s.Clamp(QualitySettings.names.Length);
            return s;
        }

        /// <summary>Writes the settings.</summary>
        public static void Save(GameSettings s)
        {
            try
            {
                PlayerPrefs.SetFloat(Prefix + "Sensitivity", s.Sensitivity);
                PlayerPrefs.SetFloat(Prefix + "HorizontalFieldOfView", s.FieldOfView);
                PlayerPrefs.SetFloat(Prefix + "MasterVolume", s.MasterVolume);
                PlayerPrefs.SetInt(Prefix + "Quality", s.Quality);
                PlayerPrefs.SetInt(Prefix + "Fullscreen", s.Fullscreen ? 1 : 0);
                PlayerPrefs.Save();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Gravelight] Could not save settings: {e.Message}");
            }
        }

        /// <summary>Applies the settings to the engine and to <paramref name="player"/> (may be null).</summary>
        public static void Apply(GameSettings s, FighterController player)
        {
            AudioListener.volume = s.MasterVolume;
            if (s.Quality >= 0 && s.Quality < QualitySettings.names.Length && QualitySettings.GetQualityLevel() != s.Quality)
                QualitySettings.SetQualityLevel(s.Quality, true);
            if (!Application.isEditor && !Application.isBatchMode && Screen.fullScreen != s.Fullscreen)
                Screen.fullScreenMode = s.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (!Application.isEditor && !Application.isBatchMode)
            {
                // A size saved from an earlier run (or a -screen-width launch) would otherwise be stretched to fill the screen.
                DisplayInfo display = Screen.mainWindowDisplayInfo;
                if (GameSettings.NeedsNativeSize(s.Fullscreen, Screen.width, Screen.height, display.width, display.height))
                    Screen.SetResolution(display.width, display.height, FullScreenMode.FullScreenWindow);
            }
            if (player == null) return;
            player.LookSensitivityScale = s.Sensitivity;
            player.SetFieldOfView(s.FieldOfView);
        }
    }
}
