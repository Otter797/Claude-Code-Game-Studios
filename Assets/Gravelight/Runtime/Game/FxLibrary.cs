using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Pictures and models for effects made at runtime (smoke, fire, caltrops), loaded from
    /// <c>Resources/Fx/FxLibrary</c>. Every slot is optional: an empty one keeps the plain shapes.
    /// Filled by the editor's Fx assets step (credits in CREDITS.md).
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Fx Library", fileName = "FxLibrary")]
    public sealed class FxLibrary : ScriptableObject
    {
        /// <summary>Where the library lives under a Resources folder.</summary>
        public const string ResourcePath = "Fx/FxLibrary";

        [Header("Smoke cloud (flipbook)")]
        public Material Smoke;
        [Min(1)] public int SmokeColumns = 8;
        [Min(1)] public int SmokeRows = 8;
        [Min(1f)] public float SmokeFramesPerSecond = 14f;
        [Tooltip("Puffs in one cloud.")]
        [Range(4, 40)] public int SmokePuffs = 16;
        [Tooltip("A puff's width as a share of the cloud's radius.")]
        [Min(0.1f)] public float SmokePuffSize = 1.5f;

        [Header("Fireball in flight (flipbook)")]
        public Material Fireball;
        [Min(1)] public int FireballColumns = 8;
        [Min(1)] public int FireballRows = 8;
        [Min(1f)] public float FireballFramesPerSecond = 30f;
        [Tooltip("The picture's width as a multiple of the fireball's diameter.")]
        [Min(0.5f)] public float FireballSize = 2.4f;
        [Tooltip("Light the fireball carries, lumens (0 = none).")]
        [Min(0f)] public float FireballLumens = 2500f;

        [Header("Fireball burst (flipbook)")]
        public Material Explosion;
        [Min(1)] public int ExplosionColumns = 5;
        [Min(1)] public int ExplosionRows = 5;
        [Min(1f)] public float ExplosionFramesPerSecond = 30f;
        [Tooltip("The picture's width as a multiple of the blast's diameter.")]
        [Min(0.5f)] public float ExplosionSize = 1.6f;
        [Tooltip("Light it throws on what is round it as it begins, lumens (0 = none).")]
        [Min(0f)] public float ExplosionLumens = 9000f;

        [Header("Flames on torches, candles and in lanterns (flipbooks)")]
        [Tooltip("Burns on wall torches. Empty keeps a plain glowing drop.")]
        public Material TorchFlame;
        [Tooltip("Burns on candles and in lanterns. Empty keeps a plain glowing drop.")]
        public Material CandleFlame;
        [Tooltip("The broad fire of a hearth, with several tongues.")]
        public Material HearthFlame;
        [Min(1)] public int FlameColumns = 8;
        [Min(1)] public int FlameRows = 4;
        [Min(1f)] public float TorchFlameFramesPerSecond = 20f;
        [Min(1f)] public float CandleFlameFramesPerSecond = 9f;
        [Min(1f)] public float HearthFlameFramesPerSecond = 16f;

        [Header("Glow inside a held orb, and the light of spells")]
        [Tooltip("A soft round glow on black, drawn facing the eye inside the glass, and as a spell's shot, tail, flash and lightning. Empty keeps plain shapes.")]
        public Material Glow;
        [Tooltip("The glow's width as a share of the glass ball it sits in.")]
        [Range(0.3f, 2f)] public float GlowSize = 1.05f;
        [Tooltip("How bright the middle of the glow is (1 = the class's own colour at full brightness).")]
        [Min(0f)] public float GlowStrength = 2.5f;

        [Header("Caltrops")]
        public GameObject Caltrop;
        [Tooltip("One caltrop's longest side, metres.")]
        [Min(0.02f)] public float CaltropSize = 0.11f;
        [Range(4, 60)] public int CaltropCount = 22;

        [Header("Smoke bomb")]
        public GameObject Bomb;
        [Min(0.02f)] public float BombSize = 0.16f;

        [Header("Volley")]
        [Tooltip("An arrow on its own Z axis, its point ahead (+Z). Empty keeps thin bars.")]
        public GameObject Arrow;
        [Min(0.1f)] public float ArrowLength = 0.75f;

        [Header("Frost nova")]
        [Tooltip("Clusters of ice, each standing on its own ground (y = 0). They break out of the floor round the wizard. Empty keeps a plain burst.")]
        public GameObject[] Ice = new GameObject[0];
        [Tooltip("How high the tallest of them stand, at the rim, metres.")]
        [Range(0.1f, 1.5f)] public float IceHeight = 0.6f;
        [Range(6, 80)] public int IceCount = 40;
        [Tooltip("Seconds until the ice has gone back into the floor.")]
        [Min(0.4f)] public float IceSeconds = 1.9f;
        [Tooltip("The frost it leaves on the floor meanwhile: a round picture, its cover in alpha. Empty = none.")]
        public Material Frost;

        [Header("Snare trap")]
        [Tooltip("A set trap, its middle at 0 on the ground. Its parts called JawFront, JawBack, SpringLeft, SpringRight and Catch turn about their own places when it shuts. Empty keeps plain blocks.")]
        public GameObject Snare;
        [Tooltip("The trap's longest side, metres.")]
        [Min(0.1f)] public float SnareSize = 0.95f;

        [Header("Blood")]
        [Tooltip("Splats that lie on the floor, cut out by alpha, their spray towards the top: a row of wet ones above a row of dry crumbs. Empty keeps flat balls.")]
        public Material Splats;
        [Min(1)] public int SplatColumns = 4;

        private static FxLibrary _instance;
        private static bool _looked;

        /// <summary>The library, or null when the project has none.</summary>
        public static FxLibrary Instance
        {
            get
            {
                if (_instance != null || _looked) return _instance;
                _looked = true;
                _instance = Resources.Load<FxLibrary>(ResourcePath);
                return _instance;
            }
        }

        // Not called Reset: Unity calls a method of that name on every new library, and logs an error when it is static.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ForgetInstance()
        {
            _instance = null;
            _looked = false;
        }
    }
}
