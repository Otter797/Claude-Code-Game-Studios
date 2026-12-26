using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Game;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// What each of the undercity's rooms is built of. They are all the same piece of a kit, and in the same stone every room
    /// looked like the last (designer, 2026-12-08) whatever stood in it: walls and vault fill most of any view. So each kind of
    /// <see cref="StoneKind"/> has walls and vaults, a floor, and piers and ribs of its own, laid on from the scans of old stone
    /// that the project has. They are shaded so that no room is much lighter than another beside the same torch, and earth and
    /// brick are drawn greyer than they were scanned: in torchlight, which is red itself, they were the colour of blood.
    /// </summary>
    internal static class UndercityStone
    {
        /// <summary>One surface: the scan it shows, how many metres that covers, how deep its bumps are, its shade, and how wet it is, 0..1.</summary>
        private readonly struct Face
        {
            public readonly string Name, Set;
            public readonly float Metres, Bumps, Wet;
            public readonly Color Shade;

            public Face(string name, string set, float metres, float bumps, Color shade, float wet = 0f)
            {
                Name = name;
                Set = set;
                Metres = metres;
                Bumps = bumps;
                Shade = shade;
                Wet = wet;
            }
        }

        // How a stone is laid on: from the sides, by where a wall stands in the world; the same, but lifted; or round a pillar, in the measure of its shape.
        private enum Laid { On, Lifted, Round }

        private const string Slates = "castle_wall_slates", Rubble = "old_stone_wall", Squared = "rock_wall_08", Moss = "mossy_stone_wall", Bricks = "castle_brick_07", Lime = "white_plaster_rough_02";

        // How far each picture is lifted on the walls that look east or west, as a share of its height: near half of it, where its level joints meet those of the other walls best.
        private static readonly Dictionary<string, float> Lifts = new Dictionary<string, float>
        {
            [Bricks] = 16f / 34f, [Squared] = 0.464f, [Slates] = 0.444f, [Rubble] = 0.5f, [Moss] = 0.461f, [Lime] = 0.4f,
        };

        // Floors and trims that more than one kind has. The trims show flagstones upright: squared blocks with their joints.
        private static readonly Face
            Earth = new Face("Earth", "dirt_floor", 3f, 1.4f, new Color(0.5f, 0.57f, 0.66f)),
            Trim = new Face("PlainTrim", Flagstones.Set, 3f, 1.1f, new Color(1.14f, 1.12f, 1.06f)),
            DarkTrim = new Face("DarkTrim", Flagstones.Set, 3f, 1.1f, new Color(0.86f, 0.83f, 0.8f)),
            PaleTrim = new Face("PaleTrim", Flagstones.Set, 3f, 1.1f, new Color(1.25f, 1.24f, 1.2f)),
            None = default;   // the tunnels' own

        // Walls and vaults, floor, piers and ribs.
        private static readonly (StoneKind kind, Face wall, Face floor, Face trim)[] Kinds =
        {
            (StoneKind.Sewer, None, new Face("Cobbles", "cobblestone_floor_08", 3f, 1.3f, new Color(0.56f, 0.58f, 0.56f), 0.3f), None),
            (StoneKind.Brick, new Face("Brick", Bricks, 2.4f, 1.2f, new Color(0.8f, 0.92f, 1.02f)), Earth, PaleTrim),
            (StoneKind.Blocks, new Face("Blocks", Squared, 3f, 1.3f, new Color(0.92f, 0.93f, 0.95f)), new Face("Flags", Flagstones.Set, Flagstones.Metres, 1.1f, Color.white), PaleTrim),
            (StoneKind.Rubble, new Face("Rubble", Rubble, 3f, 1.4f, new Color(0.64f, 0.65f, 0.68f)), None, DarkTrim),
            (StoneKind.Plaster, new Face("Plaster", Lime, 3.5f, 1.4f, new Color(0.78f, 0.78f, 0.86f), 0.2f), new Face("WetFlags", Flagstones.Set, Flagstones.Metres, 1.1f, new Color(0.84f, 0.9f, 0.82f), 0.35f), Trim),
            (StoneKind.Drowned, new Face("Drowned", Moss, 3f, 1.3f, new Color(0.76f, 0.86f, 0.76f), 0.4f), new Face("WetFloor", "monastery_stone_floor", 3f, 1.2f, new Color(0.78f, 0.84f, 0.8f), 0.4f), DarkTrim),
            (StoneKind.Limewashed, new Face("Limewashed", Rubble, 2.6f, 1.2f, new Color(0.77f, 0.81f, 0.88f)), Earth, DarkTrim),
            (StoneKind.Slates, new Face("Slates", Slates, 2.5f, 1.2f, new Color(0.7f, 0.7f, 0.7f)), Earth, Trim),
            (StoneKind.PaleBlocks, new Face("PaleBlocks", Squared, 3.6f, 1.2f, new Color(1.18f, 1.19f, 1.2f)), new Face("PaleFlags", Flagstones.Set, Flagstones.Metres, 1f, new Color(1.2f, 1.2f, 1.18f)), PaleTrim),
        };

        /// <summary>The stones of every kind of masonry, by its number. What a kind has none of its own for is left empty.</summary>
        internal static KitStone[] Make()
        {
            var made = new Dictionary<string, Material>();
            Material Of(Face face, Laid how = Laid.On)
            {
                if (face.Set == null) return null;
                string name = how == Laid.On ? face.Name : face.Name + "_" + how;
                if (made.TryGetValue(name, out Material known)) return known;
                Material stone = Step1GreyboxMenu.MaterialAsset("Catacomb_" + name, Color.white, 0f, 0.2f);
                ManorArt.ApplyScanned(stone, face.Set, face.Metres, face.Bumps, ownMeasure: how == Laid.Round);
                if (how == Laid.Lifted) Lift(stone, face.Set);
                if (face.Set == Slates && VaultSlates.Colours() is Texture2D even) stone.SetTexture("_BaseColorMap", even);
                ManorArt.Tint(stone, face.Shade);
                // Wet stone is smooth all over, and shines where it was smooth already.
                stone.SetFloat("_SmoothnessRemapMin", 0.55f * face.Wet);
                stone.SetFloat("_SmoothnessRemapMax", 1f);
                EditorUtility.SetDirty(stone);
                return made[name] = stone;
            }
            var stones = new KitStone[System.Enum.GetValues(typeof(StoneKind)).Length];
            foreach ((StoneKind kind, Face wall, Face floor, Face trim) in Kinds) stones[(int)kind] = new KitStone(Of(wall), Of(floor), Of(trim), Of(wall, Laid.Round), Of(wall, Laid.Lifted));
            return stones;
        }

        /// <summary>Lifts the picture of a wall's stone, for the walls that look east or west (see <see cref="KitWalls"/>).</summary>
        internal static void Lift(Material stone, string set)
        {
            stone.SetTextureOffset("_BaseColorMap", new Vector2(0f, Lifts[set]));
            EditorUtility.SetDirty(stone);
        }
    }
}
