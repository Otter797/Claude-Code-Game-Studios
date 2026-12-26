using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>
    /// One weapon a class can take into a raid: its stash item, its moveset (melee) or ranged tuning,
    /// how it looks in the hands, and the ammunition it brings. A class lists its weapons in
    /// <see cref="ClassConfig.Weapons"/>; see design/combat-movesets.md.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Weapon Config", fileName = "WeaponConfig")]
    public sealed class WeaponConfig : ScriptableObject
    {
        [Tooltip("The stash item that is this weapon.")]
        public string ItemId = "longsword";
        public string DisplayName = "Longsword";
        [Tooltip("One line for the character screen.")]
        [TextArea] public string Summary = "";

        [Header("How it fights")]
        [Tooltip("The melee moveset. For a ranged weapon this is the class's fallback and is not used while it is held.")]
        public LongswordConfig Melee;
        [Tooltip("Ranged tuning; set = LMB shoots and RMB aims instead of swinging and blocking.")]
        public BowConfig Ranged;

        [Header("Look")]
        public WeaponVisual Visual;
        [Tooltip("The model held in first person; null = the stand-in built from Visual.")]
        public GameObject HeldModel;
        public string HeldParts = "";
        public string HeldGripPart = "handle";
        public string HeldTipPart = "blade";
        [Min(0.05f)] public float HeldLength = 0.32f;
        [Range(0f, 1f)] public float HeldGripAt;
        public bool HeldFlip;
        public float HeldYaw;
        public Vector3 HeldOffset = new Vector3(0f, -0.12f, 0f);
        [Tooltip("How the model departs from a blade stood up in the fist (see HeldStyle).")]
        public HeldStyle Held;

        [Header("Ammunition")]
        [Tooltip("Gear taken into a raid with this weapon (bolts).")]
        public ItemCount[] ExtraLoadout = new ItemCount[0];
    }
}
