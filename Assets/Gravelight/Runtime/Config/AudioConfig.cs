using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>
    /// Build step 6 sound: which clip plays for what, and how loud. The clips are synthesized
    /// placeholders (tools/audio/gen_sfx.py) until the real sound list is sourced.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Audio Config", fileName = "AudioConfig")]
    public sealed class AudioConfig : ScriptableObject
    {
        [Header("Player")]
        public AudioClip Swing;
        public AudioClip Dodge;
        public AudioClip[] Footsteps = new AudioClip[0];
        [Min(0.2f)] public float StrideMetres = 1.9f;
        [Range(0f, 1f)] public float FootstepVolume = 0.35f;

        [Header("Combat")]
        public AudioClip HitFlesh;
        public AudioClip BlockClang;
        [Range(0f, 1f)] public float CombatVolume = 0.8f;

        [Header("Enemies")]
        public AudioClip HoundGrowl;
        public AudioClip GhoulScreech;
        public AudioClip BoltCast;
        [Range(0f, 1f)] public float EnemyVolume = 0.8f;

        [Header("Loot")]
        public AudioClip Coins;
        public AudioClip LockOpen;
        [Range(0f, 1f)] public float LootVolume = 0.7f;

        [Header("Lockpicking")]
        public AudioClip LockClick;
        public AudioClip PickStrain;
        public AudioClip PickSnap;
        [Range(0f, 1f)] public float LockpickVolume = 0.6f;

        [Header("Raid")]
        [Tooltip("The bells at the bell time (the hunters are loose).")]
        public AudioClip Bell;
        [Range(0f, 1f)] public float BellVolume = 0.8f;

        [Header("Ambience")]
        public AudioClip Wind;
        [Range(0f, 1f)] public float WindVolume = 0.18f;
        public AudioClip TorchCrackle;
        [Range(0f, 1f)] public float TorchVolume = 0.35f;
        [Min(0.5f)] public float TorchHearingRange = 7f;
        public AudioClip Drip;
        [Range(0f, 1f)] public float DripVolume = 0.25f;
        [Tooltip("Seconds between distant drips (random in range).")]
        public Vector2 DripInterval = new Vector2(4f, 10f);
    }
}
