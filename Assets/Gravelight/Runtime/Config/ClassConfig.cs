using System;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>The head of a stand-in weapon, on top of its blade or shaft.</summary>
    public enum WeaponHead
    {
        None,
        /// <summary>A flanged ball (mace).</summary>
        Mace,
        /// <summary>A wide flat blade to one side (axe).</summary>
        Axe,
        /// <summary>A leaf-shaped point (spear).</summary>
        SpearTip,
        /// <summary>Limbs across the top (crossbows).</summary>
        Crossbow,
        /// <summary>A glowing ball (spell orb, wand tip).</summary>
        Orb,
    }

    /// <summary>Placeholder first-person weapon shape (until the real models arrive).</summary>
    [Serializable]
    public struct WeaponVisual
    {
        [Tooltip("Blade or shaft length, metres.")]
        [Min(0.05f)] public float BladeLength;
        [Min(0.005f)] public float BladeWidth;
        [Min(0.005f)] public float BladeThickness;
        [Min(0.02f)] public float GripLength;
        public bool Crossguard;
        public Color Tint;

        [Tooltip("Build this shape from simple parts in place of the prop longsword (weapons with no model yet).")]
        public bool StandIn;
        public WeaponHead Head;
        [Tooltip("Size of the head, metres.")]
        public Vector3 HeadSize;
        public Color HeadTint;
        [Tooltip("A shield in the other hand.")]
        public bool Shield;
        [Tooltip("A second one in the other hand (twin knives).")]
        public bool Twin;
    }

    /// <summary>
    /// How a held weapon model departs from a blade stood up in the fist: squared to its own mesh,
    /// lifted into view, laid level to aim, lit from inside, or with something in the other hand.
    /// A class's own weapon and its other weapons (<see cref="WeaponConfig"/>) share it.
    /// </summary>
    [Serializable]
    public struct HeldStyle
    {
        [Tooltip("Square the model to its largest mesh's own axes before it is stood up: for a file saved lying at an angle, which would be held askew.")]
        public bool Square;
        [Tooltip("Metres the weapon rests higher on screen than a longsword does, so a short one shows more than its tip. Its reach and its swings do not change.")]
        [Min(0f)] public float Raise;
        [Tooltip("Lies level and points where you look (a crossbow), instead of standing up the blade axis. Its longest side is HeldLength; HeldGripAt runs from its back end to its front.")]
        public bool Aimed;
        [Tooltip("With Aimed: turns the model from the way its largest mesh lies, degrees, until its front points ahead and its top is up.")]
        public Vector3 Turn;
        [Tooltip("Name fragment of the part lit from inside, in the weapon's head colour (a spell orb's ball). Empty = none.")]
        public string GlowPart;
        [Tooltip("The model in the other hand (a shield). Null = the stand-in disc, for a weapon with a shield.")]
        public GameObject OffHand;
        [Tooltip("The other hand's model across its longest side, metres.")]
        [Min(0f)] public float OffHandSize;
        [Tooltip("Turns the other hand's model once its face is towards you, degrees.")]
        public Vector3 OffHandTurn;
        [Tooltip("How the player's own hands hold it, and where it rests before the eyes.")]
        public HandHold Hands;
    }

    /// <summary>One hand on a weapon, in the space of its view model: y runs up the blade, x to the edge that cuts.</summary>
    [Serializable]
    public struct HandAt
    {
        [Tooltip("This hand is on the weapon. The right one always is.")]
        public bool Holds;
        [Tooltip("The middle of the handle where the fist closes on it, metres.")]
        public Vector3 At;
        [Tooltip("Which way the handle runs on the side of the thumb. Zero = up the blade.")]
        public Vector3 Along;
        [Tooltip("Which way the knuckles face. Zero = as the edge does.")]
        public Vector3 Knuckles;
        [Tooltip("Half the thickness of the handle there, metres.")]
        [Min(0f)] public float Thick;
        [Tooltip("How far the hand may turn round the handle to keep its wrist straight, degrees either way. Zero = 75.")]
        [Min(0f)] public float Play;
        [Tooltip("Not held but borne: it hovers so far over the open palm, metres from there to the point above. Zero = it is held.")]
        [Min(0f)] public float Hovers;

        /// <summary>How the fist is turned on the weapon: its up is the handle's way on the side of the thumb, its ahead the way the knuckles face.</summary>
        public Quaternion Turn
        {
            get
            {
                Vector3 along = Along == Vector3.zero ? Vector3.up : Along;
                return Quaternion.LookRotation(Vector3.ProjectOnPlane(Knuckles == Vector3.zero ? Vector3.right : Knuckles, along), along);
            }
        }
    }

    /// <summary>How the player's own hands hold a weapon, and where it is kept before the eyes. All of it is only for the look.</summary>
    [Serializable]
    public struct HandHold
    {
        public HandAt Right;
        public HandAt Left;
        [Tooltip("Where the weapon rests before the eyes, metres: right, up, ahead. Zero = as an older weapon did.")]
        public Vector3 Rest;
        [Tooltip("Which way it points there.")]
        public Vector3 RestPoints;
        [Tooltip("Which way its edge faces there; of a weapon that shoots, which way its front does. Zero = as usual.")]
        public Vector3 RestFaces;
        [Tooltip("The same while it is held up to guard, or raised to shoot. Zero = it stays where it rests.")]
        public Vector3 Guard;
        public Vector3 GuardPoints;
        public Vector3 GuardFaces;
        [Tooltip("How heavy it is to the hand, for a longsword's 1: it takes longer to raise and hangs further behind.")]
        [Min(0f)] public float Heavy;
        [Header("A weapon with a string")]
        [Tooltip("The middle of the string when it is not drawn, and how far it comes back when it is, metres.")]
        public Vector3 String;
        public Vector3 Pull;
        [Tooltip("From the undrawn string, another point on the weapon that the arrow or the bolt lies on.")]
        public Vector3 Lies;
        [Tooltip("How long the arrow or the bolt is drawn there, metres. Zero = as long as it flies.")]
        [Min(0f)] public float ShotLength;
        [HideInInspector] public int Written;   // by which recipe the editor filled it

        // A hand so near the string holds that and not the weapon, metres.
        private const float NearString = 0.04f;

        /// <summary>The hand that carries the weapon when only one does: the right one, but of a bow, whose string that one has, the left.</summary>
        public HandAt Bearing => Left.Holds && String != Vector3.zero && (Right.At - String).magnitude < NearString ? Left : Right;
    }

    /// <summary>
    /// One playable class: its weapon, its resource and the skills it takes into a raid by default.
    /// The kit itself (which skills and perks belong to it) is fixed in <see cref="ClassKits"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Class Config", fileName = "ClassConfig")]
    public sealed class ClassConfig : ScriptableObject
    {
        public PlayerClass Class = PlayerClass.Fighter;
        public string DisplayName = "Fighter";
        [Tooltip("Shown on the stash screen.")]
        [TextArea] public string Summary = "";
        [Tooltip("Off until the class's weapon is built; the stash shows it as coming.")]
        public bool Playable = true;

        [Header("Weapon")]
        [Tooltip("Melee combo tuning (the longsword config type is used for every melee weapon).")]
        public LongswordConfig Weapon;
        [Tooltip("Stash item taken into the raid as this class's weapon.")]
        public string WeaponItemId = "longsword";
        [Tooltip("How many of this weapon a new stash holds.")]
        [Min(0)] public int StarterWeapons = 3;
        public WeaponVisual Visual = new WeaponVisual
        {
            BladeLength = 1.05f, BladeWidth = 0.055f, BladeThickness = 0.012f, GripLength = 0.2f, Crossguard = true,
            Tint = new Color(0.75f, 0.76f, 0.8f),
        };

        [Tooltip("The heaviest armour this class can wear; it wears everything lighter too.")]
        public ArmourWeight HeaviestArmour = ArmourWeight.Leather;

        [Header("In the menus")]
        [Tooltip("Who stands for this class behind the menus: one of the game's own people, by their config. Null = nobody.")]
        public BanditConfig Figure;
        [Tooltip("Shows them the other way round, left for right (an archer holds the bow in the left hand).")]
        public bool FigureMirrored;
        [Tooltip("The part of how they stand that they sway to and fro in, seconds from and to: the rest of it may be for a fight, with the weapon swung about. Both 0 = all of it, over and over.")]
        public Vector2 FigureStands;
        [Tooltip("The weapon (its item) that they have themselves, one in each hand: with it they keep both. With any other they hold what the player brings. Empty = none.")]
        public string FigureWeapon = "";

        [Header("The player's own hands")]
        [Tooltip("The arms that one sees (ArmsModel in the editor makes them). Null = the weapon alone.")]
        public GameObject Arms;
        [Tooltip("How they move and how they are lit.")]
        public HandsConfig Hands;

        [Header("First-person model")]
        [Tooltip("The model held in first person. Null = the prop longsword (PropModels), or the greybox shape above.")]
        public GameObject HeldModel;
        [Tooltip("Name fragments of the model's parts to show (comma-separated); empty shows all. The lobby showcase shows the same parts.")]
        public string HeldParts = "";
        [Tooltip("Name fragment of the part held in the fist (the handle).")]
        public string HeldGripPart = "handle";
        [Tooltip("Name fragment of the part that points away from the fist (the blade).")]
        public string HeldTipPart = "blade";
        [Tooltip("The held model's whole length, metres.")]
        [Min(0.05f)] public float HeldLength = 0.32f;
        [Tooltip("How far up the model the hand holds it: 0 the butt (a knife), 0.5 the middle (a bow).")]
        [Range(0f, 1f)] public float HeldGripAt = 0f;
        [Tooltip("Turn the model end over end. For one-piece models (no grip or tip part), which stand up along their longest side whichever end the file puts first.")]
        public bool HeldFlip;
        [Tooltip("Turns the model about its length once it stands flat-on, degrees. The longbow takes -90: its belly forward, its string towards you.")]
        public float HeldYaw;
        [Tooltip("Where the grip point sits on the view model (y runs up the blade).")]
        public Vector3 HeldOffset = new Vector3(0f, -0.12f, 0f);
        [Tooltip("How the model departs from a blade stood up in the fist (see HeldStyle).")]
        public HeldStyle Held;

        [Tooltip("A bow class shoots instead of swinging: LMB draws, RMB aims (no block). Null = melee.")]
        public BowConfig Bow;
        [Tooltip("Gear this class also takes into a raid (arrows).")]
        public ItemCount[] ExtraLoadout = new ItemCount[0];
        [Tooltip("Extra items a new stash holds for this class (arrows).")]
        public ItemCount[] StarterExtras = new ItemCount[0];

        [Tooltip("Every weapon this class can take, the class's own first. Choosing one overlays it on this config (see WithWeapon).")]
        public WeaponConfig[] Weapons = new WeaponConfig[0];

        [Header("Mana (wizard)")]
        public bool UsesMana;
        [Min(1f)] public float MaxMana = 100f;
        [Min(0f)] public float ManaRegenPerSecond = 8f;
        [Min(0f)] public float ManaRegenDelay = 1.2f;

        [Header("Skills")]
        [Tooltip("Skills equipped by default, in slot order (Q, E). Only built skills are equipped.")]
        public SkillId[] DefaultSkills = new SkillId[0];
        [Tooltip("Perks equipped by default. Only built perks are equipped.")]
        public PerkId[] DefaultPerks = new PerkId[0];

        /// <summary>The weapon in <see cref="Weapons"/> with <paramref name="itemId"/>, or null.</summary>
        public WeaponConfig FindWeapon(string itemId)
        {
            if (Weapons == null || string.IsNullOrEmpty(itemId)) return null;
            foreach (WeaponConfig w in Weapons) if (w != null && w.ItemId == itemId) return w;
            return null;
        }

        /// <summary>True when this class can take <paramref name="itemId"/> as its weapon.</summary>
        public bool CanWield(string itemId) => itemId == WeaponItemId || FindWeapon(itemId) != null;

        /// <summary>
        /// This class armed with another of its weapons: a copy with the weapon's moveset, ranged
        /// tuning, look and ammunition. Returns this config itself for its own weapon or an unknown id.
        /// </summary>
        public ClassConfig WithWeapon(string itemId)
        {
            WeaponConfig w = FindWeapon(itemId);
            if (w == null || itemId == WeaponItemId) return this;
            ClassConfig armed = Instantiate(this);
            armed.name = name;
            armed.hideFlags = HideFlags.DontSave;
            armed.WeaponItemId = w.ItemId;
            armed.Weapon = w.Melee != null ? w.Melee : Weapon;
            armed.Bow = w.Ranged;
            armed.Visual = w.Visual;
            armed.HeldModel = w.HeldModel;
            armed.HeldParts = w.HeldParts;
            armed.HeldGripPart = w.HeldGripPart;
            armed.HeldTipPart = w.HeldTipPart;
            armed.HeldLength = w.HeldLength;
            armed.HeldGripAt = w.HeldGripAt;
            armed.HeldFlip = w.HeldFlip;
            armed.HeldYaw = w.HeldYaw;
            armed.HeldOffset = w.HeldOffset;
            armed.Held = w.Held;
            armed.ExtraLoadout = w.ExtraLoadout ?? new ItemCount[0];
            return armed;
        }
    }
}
