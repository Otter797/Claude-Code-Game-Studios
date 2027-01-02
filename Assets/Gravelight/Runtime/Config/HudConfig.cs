using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>
    /// The raid display: how far it stays from the edges of the screen, how large its bars are, its colours, and when it warns.
    /// All sizes are those of a screen 1080 pixels high.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/HUD Config", fileName = "HudConfig")]
    public sealed class HudConfig : ScriptableObject
    {
        [Header("Health and mana, in the lower left corner")]
        [Tooltip("How far everything stays from the sides of the screen, and from its top and foot.")]
        public Vector2 Margin = new Vector2(44f, 38f);
        [Tooltip("The health bar with the line round it: how long and how high.")]
        public Vector2 HealthBar = new Vector2(320f, 15f);
        [Tooltip("How high the mana bar is (it is as long as the other).")]
        [Min(5f)] public float ManaBarHeight = 9f;
        public Color HealthRed = new Color(0.68f, 0.17f, 0.12f);
        public Color ManaBlue = new Color(0.25f, 0.42f, 0.74f);
        [Tooltip("A ward (Arcane Ward), over the health that it covers.")]
        public Color WardBlue = new Color(0.6f, 0.8f, 1f);
        [Tooltip("What a blow has just taken stays to be seen in the bar for this long, seconds.")]
        [Min(0f)] public float LostStays = 0.45f;
        [Tooltip("How fast it then goes, bars a second.")]
        [Min(0.05f)] public float LostGoes = 0.9f;
        public Color LostColor = new Color(0.87f, 0.72f, 0.52f, 0.85f);

        [Header("Little health left: the edges of the screen turn red")]
        [Tooltip("The share of health below which they do. 0 = never.")]
        [Range(0f, 1f)] public float LowHealth = 0.3f;
        [Tooltip("The red at the edges when there is next to none left.")]
        public Color LowHealthGlow = new Color(0.36f, 0.015f, 0.01f, 0.38f);
        [Tooltip("The part of the way from the middle of the screen to its edges that stays clear.")]
        [Range(0f, 0.95f)] public float LowHealthClear = 0.72f;
        [Tooltip("How often it swells, times a second.")]
        [Min(0f)] public float LowHealthPulse = 0.9f;

        [Header("Too many enemies at once")]
        public Color OverwhelmedColor = new Color(0.9f, 0.15f, 0.1f);
        [Tooltip("Pulses per second of the warning.")]
        [Min(0f)] public float OverwhelmedPulseRate = 2f;

        [Header("Death, in a room without a raid")]
        public string DeathText = "YOU DIED\n<size=20>Press R to restart</size>";

        [Header("Hits taken")]
        [Min(0f)] public float HitFlashDuration = 0.15f;
        [Tooltip("Seconds an arc showing where a hit came from stays up. 0 = no indicator.")]
        [Min(0f)] public float DamageIndicatorSeconds = 1.1f;
        [Tooltip("Distance of the arc from the crosshair, pixels at 1080p.")]
        [Min(20f)] public float DamageIndicatorRadius = 190f;
        [Tooltip("How long the arc is from end to end, and how thick in its middle.")]
        public Vector2 DamageIndicatorSize = new Vector2(170f, 13f);
        public Color DamageIndicatorColor = new Color(0.85f, 0.1f, 0.08f, 0.9f);
        [Tooltip("The arc's colour when the hit was blocked.")]
        public Color BlockedIndicatorColor = new Color(0.85f, 0.85f, 0.9f, 0.7f);
    }
}
