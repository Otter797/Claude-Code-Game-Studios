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
        public AudioClip[] Footsteps = new AudioClip[0];
        [Min(0.2f)] public float StrideMetres = 1.9f;
        [Range(0f, 1f)] public float FootstepVolume = 0.35f;

        [Header("Combat")]
        public AudioClip HitFlesh;
        public AudioClip BlockClang;
        [Range(0f, 1f)] public float CombatVolume = 0.8f;

        [Header("Armour (leather, mail, plate)")]
        [Tooltip("A blow lands on the player's armour, by what it is made of: leather, mail, plate.")]
        public AudioClip[] ArmourStruck = new AudioClip[0];
        [Tooltip("What a step adds to the footstep's sound, by the heaviest that is worn. One that is left out adds nothing.")]
        public AudioClip[] ArmourSteps = new AudioClip[0];
        [Tooltip("A piece is put on or taken off.")]
        public AudioClip[] ArmourPutOn = new AudioClip[0];
        [Tooltip("How loud the steps are in armour that is heard farther by the share below; the lighter it is, the quieter.")]
        [Range(0f, 1f)] public float ArmourStepVolume = 0.4f;
        [Min(0.01f)] public float ArmourLoudAt = 0.3f;

        [Header("Enemies")]
        public AudioClip HoundGrowl;
        public AudioClip GhoulScreech;
        public AudioClip BoltCast;
        [Range(0f, 1f)] public float EnemyVolume = 0.8f;

        [Header("Loot")]
        public AudioClip Coins;
        [Tooltip("A thing goes into the bag or is taken out of it: cloth and leather, whatever the thing is.")]
        public AudioClip BagRustle;
        [Tooltip("The next thing in a chest comes to light.")]
        public AudioClip FindShows;
        public AudioClip LockOpen;
        [Range(0f, 1f)] public float LootVolume = 0.7f;

        [Header("Lockpicking")]
        public AudioClip LockClick;
        public AudioClip PickStrain;
        public AudioClip PickSnap;
        [Range(0f, 1f)] public float LockpickVolume = 0.6f;

        [Header("Strongbox dial")]
        [Tooltip("Each number the dial passes.")]
        public AudioClip DialTick;
        [Tooltip("The dial landing on the number the lock wants.")]
        public AudioClip DialClick;
        [Tooltip("A wrong number: the bolts drop back.")]
        public AudioClip DialReset;
        [Range(0f, 1f)] public float DialVolume = 0.7f;

        [Header("Menus")]
        [Tooltip("Loudness of the pointer coming onto something (the dial's tick) and of pressing it (its click).")]
        [Range(0f, 1f)] public float MenuVolume = 0.3f;

        [Header("Trapped chest")]
        public AudioClip TautCord;
        public AudioClip SlackCord;
        public AudioClip Snip;
        [Tooltip("The slow match catches fire; and burns, played over and over.")]
        public AudioClip MatchLit;
        public AudioClip MatchBurns;
        [Tooltip("The powder goes off.")]
        public AudioClip Bang;
        public AudioClip LidRises;
        [Range(0f, 1f)] public float TrapVolume = 0.7f;

        [Header("Hidden mechanism")]
        public AudioClip HandSlides;
        public AudioClip PressSolid;
        public AudioClip PressGives;
        public AudioClip PressLoose;
        public AudioClip CatchSprings;
        public AudioClip StonesSlide;
        [Range(0f, 1f)] public float LatchVolume = 0.7f;

        [Header("Warded vault")]
        [Tooltip("A rune lights up or is touched. Each of the six has its own note: so many half-tones over the clip's, clockwise from the top.")]
        public AudioClip RuneTone;
        public float[] RuneNotes = { 0f, 3f, 5f, 7f, 10f, 12f };
        [Tooltip("One of the ward's rings breaks; and the ward flares up against who touched it wrongly.")]
        public AudioClip WardBreaks;
        public AudioClip WardFlares;
        [Range(0f, 1f)] public float WardVolume = 0.6f;

        [Header("Ritual skulls")]
        [Tooltip("The voices of the skulls, from the left.")]
        public AudioClip[] SkullWhispers;
        [Tooltip("A candle is set on one; its flame leaps up in the right one; it turns cold and goes out on any other.")]
        public AudioClip CandleSet;
        public AudioClip FlameLeaps;
        public AudioClip FlameDies;
        [Range(0f, 1f)] public float SkullsVolume = 0.65f;

        [Header("Winch")]
        [Tooltip("A spoke lifts the catch; the wheel is hauled on by a spoke; the spokes tear out of the hands; the gate is up.")]
        public AudioClip WinchTicks;
        public AudioClip WinchHauls;
        public AudioClip WinchSlips;
        public AudioClip GateUp;
        [Range(0f, 1f)] public float WinchVolume = 0.8f;

        [Header("Puzzle box")]
        [Tooltip("A ring is pushed round by a sign; a sun comes to the mark; the lid springs open.")]
        public AudioClip BoxTurns;
        public AudioClip BoxSun;
        public AudioClip BoxOpens;
        [Range(0f, 1f)] public float BoxVolume = 0.7f;

        [Header("Alchemist's seal")]
        [Tooltip("A jar is taken or set down; it is poured out; the seal takes that in; it breaks; a wrong mixture boils over.")]
        public AudioClip JarTaken;
        public AudioClip JarPours;
        public AudioClip SealDrinks;
        public AudioClip SealBreaks;
        public AudioClip SealFumes;
        [Range(0f, 1f)] public float SealVolume = 0.75f;

        [Header("Cursed relic")]
        [Tooltip("Holy water hisses on it; it wakes in the hands; its heart beats once; it writhes; the curse lets go of it; it falls back on its altar.")]
        public AudioClip RelicHisses;
        public AudioClip RelicWakes;
        public AudioClip RelicBeats;
        public AudioClip RelicWrithes;
        public AudioClip RelicYields;
        public AudioClip RelicFalls;
        [Range(0f, 1f)] public float RelicVolume = 0.8f;

        [Header("Pickpocketing")]
        [Tooltip("The coins in the purse as it turns at the end of its swing; the sleeper breathes; a hand closes on the purse; its cord is cut; the hand closes on nothing, and the sleeper starts.")]
        public AudioClip PurseSwings;
        public AudioClip SleeperBreathes;
        public AudioClip PurseCaught;
        public AudioClip PurseCut;
        public AudioClip PurseMissed;
        [Range(0f, 1f)] public float PurseVolume = 0.7f;

        [Header("Raid")]
        [Tooltip("The bells at the bell time (the hunters are loose).")]
        public AudioClip Bell;
        [Range(0f, 1f)] public float BellVolume = 0.8f;

        [Header("Music")]
        [Tooltip("Loops on the hub screens (lobby, stash, trader); fades out in a raid. CC0, see CREDITS.md.")]
        public AudioClip HubMusic;
        [Range(0f, 1f)] public float MusicVolume = 0.35f;
        [Tooltip("Seconds to fade the hub music in or out.")]
        [Min(0.05f)] public float MusicFadeSeconds = 1.5f;

        [Header("Ambience")]
        public AudioClip TorchCrackle;
        [Range(0f, 1f)] public float TorchVolume = 0.35f;
        [Min(0.5f)] public float TorchHearingRange = 7f;
        public AudioClip Drip;
        [Range(0f, 1f)] public float DripVolume = 0.25f;
        [Tooltip("Seconds between distant drips (random in range).")]
        public Vector2 DripInterval = new Vector2(4f, 10f);
    }
}
