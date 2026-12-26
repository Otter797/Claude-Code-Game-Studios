using System;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>Which dressing prop to place.</summary>
    public enum DressingKind { Barrel, Crate }

    /// <summary>One barrel or crate standing in a room.</summary>
    [Serializable]
    public struct DressingSpot
    {
        public DressingKind Kind;
        public Vector3 Position;
        public float Yaw;

        public DressingSpot(DressingKind kind, Vector3 position, float yaw)
        {
            Kind = kind;
            Position = position;
            Yaw = yaw;
        }
    }

    /// <summary>One treasure item's place in a room.</summary>
    [Serializable]
    public struct TreasureSpot
    {
        [Tooltip("Which item lies here (an id from RaidConfig.LooseTreasures).")]
        public string ItemId;
        public Vector3 Position;
        public float Yaw;

        public TreasureSpot(string itemId, Vector3 position, float yaw)
        {
            ItemId = itemId;
            Position = position;
            Yaw = yaw;
        }
    }

    /// <summary>
    /// Real models for props that used to be greybox shapes (credits in CREDITS.md). Every slot is
    /// optional: an empty slot keeps the greybox shape. Sizes and turns are here so a replacement
    /// model can be dialled in without code.
    /// </summary>
    [CreateAssetMenu(menuName = "Gravelight/Prop Models", fileName = "PropModels")]
    public sealed class PropModels : ScriptableObject
    {
        [Header("The player's sword (first person)")]
        public GameObject Longsword;
        [Tooltip("Turns the model so its blade runs up the view model's Y axis with the crossguard across X.")]
        public Vector3 LongswordEuler = new Vector3(0f, 90f, -90f);
        [Tooltip("Where the model's origin sits on the view model (the crossguard).")]
        public Vector3 LongswordOffset = new Vector3(0f, 0.04f, 0f);
        [Min(0.01f)] public float LongswordScale = 0.85f;

        [Header("Chests")]
        public GameObject Chest;
        [Min(0.2f)] public float ChestWidth = 1.1f;
        public float ChestYaw;
        [Tooltip("Name fragment of the part that is the chest's body (measured for size).")]
        public string ChestBodyPart = "container";
        [Tooltip("Name fragments of parts shown only once the chest is open (comma-separated).")]
        public string ChestTreasureParts = "goldpile,skull";

        [Header("Wall torches")]
        public GameObject WallTorch;
        [Min(0.1f)] public float WallTorchHeight = 0.6f;
        public float WallTorchYaw = 90f;
        [Tooltip("Nudges the flame from the torch's head (x across, y up, z out from the wall).")]
        public Vector3 WallTorchFlame = Vector3.zero;

        [Header("Candles and lanterns")]
        public GameObject Candlestick;
        [Min(0.05f)] public float CandlestickHeight = 0.3f;
        public GameObject Lantern;
        [Min(0.1f)] public float LanternHeight = 0.55f;
        [Tooltip("How strong the light of a lantern on the floor is. In candela, whatever its name says.")]
        [Min(0f)] public float LanternLumens = 100f;
        [Tooltip("Materials of the lantern's model to replace once it is placed (see ModelFit.Swap): its panes, which come painted black.")]
        public MaterialSwap[] LanternSwaps;
        [Tooltip("Where the lantern's flame is, from the middle of its foot, as shares of its height: on the wick of the candle inside.")]
        public Vector3 LanternFlame = new Vector3(0.001f, 0.44f, -0.011f);
        [Tooltip("How wide and how tall that flame is, as shares of the lantern's height. Zero = no flame.")]
        public Vector2 LanternFlameSize = new Vector2(0.045f, 0.1f);
        [Tooltip("The small glow a flame gives the lantern, candlestick or torch that holds it, lumens. The light it gives the room leaves that thing out: from so close it would draw it plain white. 0 = no glow.")]
        [Min(0f)] public float HolderGlowLumens = 2.5f;
        [Tooltip("How far that glow reaches, metres.")]
        [Min(0.05f)] public float HolderGlowRange = 0.8f;
        public Color HolderGlowColor = new Color(1f, 0.72f, 0.45f);

        [Header("The postern door")]
        [Tooltip("Fitted to the doorway's width. It turns about its left edge, seen from the front (-Z), so that is where its hinges belong.")]
        public GameObject Door;
        public float DoorYaw;

        [Header("Room dressing")]
        public GameObject Barrels;
        [Tooltip("Name fragment of the single barrel to use from the set.")]
        public string BarrelPart = "barrel01";
        [Min(0.2f)] public float BarrelHeight = 0.95f;
        public GameObject Crate;
        [Min(0.2f)] public float CrateWidth = 0.95f;

        [Header("What holds up the hall's girders")]
        [Tooltip("A pier that stands on its origin: fitted to the layout's PillarSize across, and up to the timber it carries. Empty = plain blocks.")]
        public GameObject Pier;
        [Tooltip("How high the pier's square foot is, metres: it stops one as far out as the whole pier is wide.")]
        [Min(0f)] public float PierFootHeight = 0.34f;
        [Tooltip("How wide the pier's shaft is above that, metres.")]
        [Min(0.1f)] public float PierShaftWidth = 1f;

        [Header("Wall and floor kit (clads the manor's rooms; empty = plain walls)")]
        [Tooltip("A wall module: stands on the north (+Z) side of its origin, its length along X.")]
        public GameObject KitWall;
        [Tooltip("A wall module with an arched doorway in its middle, same placing as the wall.")]
        public GameObject KitDoorway;
        [Tooltip("A square floor module centred on its origin.")]
        public GameObject KitFloor;
        [Tooltip("On = roofed rooms are floored with the kit's modules. Off = they show the plain floor (wooden planks) and only rooms open to the sky use a kit floor.")]
        public bool KitFloorIndoors;
        [Tooltip("The floor module for rooms that are open to the sky.")]
        public GameObject KitOpenFloor;
        [Tooltip("Length of a wall module and side of a floor module, metres.")]
        [Min(0.5f)] public float KitModule = 4f;
        [Tooltip("From a wall module's origin to the back of its wall, metres.")]
        [Min(0f)] public float KitWallBack = 1.9f;
        [Tooltip("Gap between the back of a wall module and the plain wall behind it, metres.")]
        [Min(0f)] public float KitWallGap = 0.02f;
        [Tooltip("How far a wall module's brick face stands in front of its back, metres. Things that hang on a wall (portraits, the alchemist's seal) move out by this plus the gap.")]
        [Min(0f)] public float KitWallRelief = 0.2f;
        [Tooltip("Every door and exit is cut this wide when the kit is used: the doorway module's arch plus a margin, so the plain wall's cut ends sit behind the arch.")]
        [Min(0.5f)] public float KitDoorwayWidth = 2f;

        [Header("Furniture and decor")]
        [Tooltip("The models a map's Decor spots name. Empty = no furniture is placed.")]
        public DecorCatalog Decor;

        [Header("Performance")]
        [Tooltip("Dense props (candlestick, skulls) are hidden beyond this distance, metres.")]
        [Min(2f)] public float DenseCullDistance = 16f;
    }
}
