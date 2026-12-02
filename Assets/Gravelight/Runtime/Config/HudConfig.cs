using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>Layout and colours for the step-1 HUD.</summary>
    [CreateAssetMenu(menuName = "Gravelight/HUD Config", fileName = "HudConfig")]
    public sealed class HudConfig : ScriptableObject
    {
        public Vector2 BarSize = new Vector2(440f, 28f);
        public Vector2 ScreenMargin = new Vector2(32f, 32f);
        [Min(0f)] public float BarSpacing = 8f;
        public Color HealthColor = new Color(0.72f, 0.12f, 0.1f);
        public Color StaminaColor = new Color(0.25f, 0.7f, 0.3f);
        public Color StaminaRegenBlockedColor = new Color(0.45f, 0.45f, 0.45f);
        public Color BarBackgroundColor = new Color(0f, 0f, 0f, 0.6f);
        public string OverwhelmedText = "OVERWHELMED";
        public Color OverwhelmedColor = new Color(0.9f, 0.15f, 0.1f);
        [Min(10)] public int OverwhelmedFontSize = 48;
        [Tooltip("Pulses per second of the Overwhelmed indicator.")]
        [Min(0f)] public float OverwhelmedPulseRate = 2f;
        [Min(8)] public int SmallFontSize = 22;
        public string DeathText = "YOU DIED\n<size=20>Press R to restart</size>";
        [Min(0f)] public float HitFlashDuration = 0.15f;

        [Header("Damage direction indicator")]
        [Tooltip("Seconds an arc showing where a hit came from stays up. 0 = no indicator.")]
        [Min(0f)] public float DamageIndicatorSeconds = 1.1f;
        [Tooltip("Distance of the arc from the crosshair, pixels at 1080p.")]
        [Min(20f)] public float DamageIndicatorRadius = 190f;
        public Vector2 DamageIndicatorSize = new Vector2(120f, 12f);
        public Color DamageIndicatorColor = new Color(0.85f, 0.1f, 0.08f, 0.9f);
        [Tooltip("The arc's colour when the hit was blocked.")]
        public Color BlockedIndicatorColor = new Color(0.85f, 0.85f, 0.9f, 0.7f);
    }
}
