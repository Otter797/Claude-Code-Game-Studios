using System;
using Gravelight.Config;
using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Where the undercity's furniture stands and where water lies on its floors. Every room is the same vault, twelve metres
    /// square on four pillars, so what stands in it says what it is for. Along each wall there is a bay between two piers, 3.2 m
    /// wide and 0.4 m deep, either side of its opening and, where it has none, a third in the middle. What stands out in a room
    /// keeps clear of the way round the pillars (WalkableMapsTests walks it).
    /// </summary>
    public static class UndercityDecor
    {
        /// <summary>From a room's middle to its walls, metres.</summary>
        private const float Wall = UndercityLayout.Cell * 0.5f;
        // How far from a wall the middle lies of what is built up against it (half as deep as it is, and a hair).
        private const float Bones = Wall - 0.216f, Drain = Wall - 0.168f, Basin = Wall - 0.513f, Casks = Wall - 0.585f, Cell = Wall - 1.102f;
        private const float North = 180f, South = 0f, East = -90f, West = 90f;   // the way a thing looks that stands at that wall

        /// <summary>One room to furnish: places in it are given from its middle, x to the east and z to the north.</summary>
        private readonly struct Room
        {
            private readonly Func<float, float, Vector3> _at;
            private readonly float _turn;
            public Room(Func<int, int, float, float, Vector3> at, int row, int column) => (_at, _turn) = ((x, z) => at(row, column, x, z), 0f);
            private Room(Func<float, float, Vector3> at, float turn) => (_at, _turn) = (at, turn);

            /// <summary>
            /// What lies behind a room's gate, where the plan has an empty cell (see <see cref="WaysOut"/>): places in it are given from the gate,
            /// x to the right of whoever stands before it and z on into it, and a thing of yaw 0 looks that way too.
            /// </summary>
            /// <param name="outward">The way one looks through the gate, degrees.</param>
            public static Room Behind(Func<int, int, float, float, Vector3> at, int row, int column, float outward) => new Room((x, z) =>
            {
                Vector3 to = Quaternion.Euler(0f, outward, 0f) * new Vector3(x, 0f, z - Wall);
                return at(row, column, to.x, to.z);
            }, outward);

            public DecorSpot S(string id, float x, float z, float yaw, float y = 0f) => new DecorSpot(id, _at(x, z) + Vector3.up * y, yaw + _turn);
            public DecorSpot On(string id, float x, float z, float yaw) => new DecorSpot(id, _at(x, z), yaw + _turn, rest: true);
            public DecorSpot AtWall(string id, float x, float z, float yaw) => new DecorSpot(id, _at(x, z), yaw + _turn, againstWall: true);
            public DecorSpot InCorner(string id, float x, float z, float yaw) => new DecorSpot(id, _at(x, z), yaw + _turn, inCorner: true);
            public PuddleSpot Water(float x, float z, float size, float yaw, int shape) => new PuddleSpot(_at(x, z), size, yaw + _turn, shape);
        }

        /// <summary>The furniture. <paramref name="at"/> gives the place in a room: its row and column in the plan, metres east and north of its middle.</summary>
        public static DecorSpot[] Default(Func<int, int, float, float, Vector3> at)
        {
            Room ossuary = new Room(at, 0, 0), cistern = new Room(at, 0, 2), cache = new Room(at, 0, 4), cells = new Room(at, 2, 0), undercroft = new Room(at, 2, 2),
                flooded = new Room(at, 2, 4), catacombs = new Room(at, 2, 6), sewer = new Room(at, 4, 2), reliquary = new Room(at, 4, 6);
            Room toOssuary = new Room(at, 0, 1), toCache = new Room(at, 0, 3), underOssuary = new Room(at, 1, 0), underCistern = new Room(at, 1, 2), underCache = new Room(at, 1, 4),
                toCells = new Room(at, 2, 1), toFlooded = new Room(at, 2, 3), toCatacombs = new Room(at, 2, 5), toSewer = new Room(at, 3, 2), toReliquary = new Room(at, 3, 6);
            Room hatch = Room.Behind(at, 0, 5, 90f), stair = Room.Behind(at, 1, 6, 0f), steps = Room.Behind(at, 4, 5, -90f);
            return new[]
            {
                // ---- Sewer Gate: the drain the thieves come in by ----
                sewer.S(Pieces.Drain, 0f, -Drain, South), sewer.InCorner("coffin", -4.4f, 4.6f, 90f), sewer.InCorner("stone_heap", 4.6f, 4.6f, -135f),
                sewer.S("candle_cluster", -3.62f, -5.15f, 40f), sewer.AtWall("bench", -5.5f, -0.35f, West), sewer.S("bucket_tall", -5.45f, 0.72f, 20f), sewer.On("lantern_wood", -5.6f, -0.62f, 30f),
                sewer.AtWall("sack", 5.5f, -0.75f, East), sewer.S("sack", 5.45f, 0.3f, -70f), sewer.S("broom_lying", 4.7f, 1.05f, 25f),
                sewer.AtWall("rocks_moss_b", 4.0f, -5.5f, South), sewer.S("rat", 2.2f, 3.9f, 40f), sewer.S("rat", 1.75f, -5.3f, 150f),
                sewer.S("web_a", -5.0f, 5.0f, 135f, 2.9f), sewer.S("web_b", 5.0f, -5.0f, -45f, 3.0f),

                // ---- Undercroft: where the bandits keep watch, eat and mend their arms ----
                undercroft.AtWall("weapon_rack", 5.5f, 3.55f, East), undercroft.AtWall("armour", -5.7f, 3.3f, West), undercroft.InCorner("sack", -5.1f, -5.2f, 0f),
                undercroft.S("oak_table", -3.95f, -3.95f, 45f), undercroft.S("stool_rough", -4.86f, -3.05f, 130f), undercroft.S("stool_rough", -3.02f, -4.88f, -50f),
                undercroft.On("candle_cluster", -3.9f, -4.0f, 10f), undercroft.On("tavern_mug", -4.38f, -3.42f, 160f), undercroft.On("tavern_mug", -3.42f, -4.4f, 20f),
                undercroft.On("tavern_plate", -4.22f, -3.82f, 0f), undercroft.On("jug", -3.62f, -3.98f, 70f), undercroft.On("tavern_bottle", -4.12f, -4.1f, 0f), undercroft.On("cutting_board", -3.72f, -4.38f, 40f),
                undercroft.S("grindstone", 5.25f, -3.15f, 0f), undercroft.S("bucket_wide", 5.3f, -4.1f, 30f), undercroft.S("rat", -5.3f, -2.7f, 110f),
                undercroft.S("web_a", -5.0f, -5.0f, 45f, 2.9f), undercroft.S("web_c", 5.0f, 5.0f, -135f, 3.0f),

                // ---- Smugglers' Cache: wine that never paid its tax, and a table to count at ----
                cache.S(Pieces.Casks, 0f, Casks, North), cache.InCorner("wine_barrel", 4.6f, 4.6f, 0f), cache.InCorner("crate_long", -4.5f, -4.6f, 80f),
                cache.AtWall("sack", -5.6f, 3.3f, West), cache.AtWall("sack", -5.5f, -2.85f, West), cache.AtWall("sack", -5.5f, -3.75f, West), cache.S("sack", -4.75f, -3.3f, 60f),
                // (The table stands well clear of the lantern at the way out, which would burn the books on it white.)
                cache.AtWall("oak_table", 5.4f, 3.9f, East), cache.S("stool_rough", 4.72f, 3.8f, 90f), cache.On("candle_cluster", 5.55f, 4.35f, 0f), cache.On("scales", 5.6f, 3.8f, East),
                cache.On("book_pile_b", 5.55f, 3.36f, -80f), cache.On("tavern_bottle", 5.78f, 4.05f, 0f), cache.On("tavern_mug", 5.3f, 4.1f, 60f),
                cache.S("lantern_lit", 1.25f, 4.8f, 20f), cache.S("basket", -3.35f, -5.55f, 15f), cache.S("broom", -2.72f, -5.72f, 10f),
                cache.S("rat", 2.6f, 4.75f, -120f), cache.S("web_b", 5.0f, 5.0f, -135f, 2.9f),

                // ---- Cistern: the city's water, and what came to drink at it ----
                cistern.S(Pieces.Basin, 0f, Basin, North), cistern.On("lantern_lit", -1.05f, 5.09f, 25f), cistern.S(Pieces.Drain, Drain, 4.0f, East),
                cistern.InCorner("bucket_wide", -4.8f, -4.8f, 0f), cistern.AtWall("wash_tub", -5.5f, -3.5f, West), cistern.S("bucket_tall", -5.45f, -2.75f, 40f), cistern.S("stool_rough", -4.55f, -4.05f, 60f),
                cistern.S("bucket_wide", -5.5f, 3.1f, 30f), cistern.S("bucket_tall", 1.75f, 5.15f, 0f), cistern.S("bucket_tall", -1.68f, 4.98f, 70f),
                cistern.S(Pieces.Loose, 1.3f, 3.55f, 20f), cistern.S(Pieces.Loose, -4.35f, 1.1f, 160f), cistern.AtWall("rocks_moss_a", 5.3f, -2.95f, East),
                cistern.S("broom_lying", -3.6f, -5.2f, 80f), cistern.S("web_a", -5.0f, -5.0f, 45f, 2.9f),

                // ---- Old Cells: one is left standing, and the table of whoever kept the keys ----
                cells.S(Pieces.Cell, -Cell, 0f, West), cells.AtWall("bed_cell", -3.05f, 4.9f, North), cells.S("manhole", -3.6f, -3.6f, 0f),
                cells.AtWall("oak_table", 5.4f, -3.3f, East), cells.S("stool_rough", 4.7f, -3.25f, 90f), cells.On("candle_cluster", 5.6f, -2.85f, 30f), cells.On("bowl_b", 5.4f, -3.35f, 0f),
                cells.On("tavern_mug", 5.62f, -3.55f, 200f), cells.On("book_pile_c", 5.55f, -3.9f, -80f),
                cells.AtWall("bench", 3.25f, 5.5f, North), cells.S("bucket_wide", 5.45f, 3.0f, 0f), cells.S("bucket_tall", -2.72f, -5.45f, 0f), cells.S(Pieces.Loose, 3.7f, 3.3f, 75f),
                cells.S("rat", -4.55f, 2.75f, 60f), cells.S("web_b", -5.0f, 5.0f, 135f, 2.9f), cells.S("web_c", 5.0f, -5.0f, -45f, 3.0f),

                // ---- Flooded Vault: tombs that the water got into ----
                flooded.S(Pieces.Drain, 0f, -Drain, South), flooded.AtWall("stone_casket_broken", -5.3f, 3.6f, West), flooded.AtWall("stone_casket_cracked", -5.3f, -3.55f, West),
                flooded.AtWall("coffin", -3.55f, 5.5f, 90f), flooded.AtWall("rocks_moss_b", 3.1f, 5.5f, North), flooded.AtWall("rocks_moss_a", 5.3f, -3.2f, East),
                flooded.S("stone_heap", -1.75f, -5.3f, 15f), flooded.S(Pieces.Loose, 4.7f, 2.95f, -30f), flooded.S(Pieces.Loose, -3.9f, 1.6f, 200f),
                flooded.S("rat", 1.7f, -4.9f, 100f), flooded.S("web_a", 5.0f, -5.0f, -45f, 2.9f), flooded.S("web_c", -5.0f, 5.0f, 135f, 3.0f),

                // ---- Ossuary: the bones of the old graveyards, stacked to the skulls ----
                ossuary.S(Pieces.Bones, 0f, Bones, North), ossuary.S(Pieces.Bones, 4f, Bones, North), ossuary.S(Pieces.Bones, Bones, 4f, East),
                ossuary.S(Pieces.Bones, -Bones, -4f, West), ossuary.S(Pieces.Bones, -4f, -Bones, South),
                ossuary.AtWall("stone_casket", 5.3f, -3.5f, East), ossuary.AtWall("stone_casket_broken", 3.55f, -5.3f, South), ossuary.AtWall("coffin", -5.5f, 3.55f, 0f),
                ossuary.S("candle_cluster", 0.75f, 5.3f, 0f), ossuary.S("candle_cluster", -0.95f, 5.28f, 130f), ossuary.S("candle_cluster", 5.28f, 3.1f, 70f), ossuary.S("candle_cluster", -4.9f, -5.2f, 200f),
                ossuary.On("candle_cluster", 5.3f, -3.1f, 20f), ossuary.S("candlestand", 5.15f, 5.1f, -135f),
                ossuary.S(Pieces.Loose, -3.75f, -4.35f, 40f), ossuary.S(Pieces.Loose, 1.5f, 3.9f, 190f), ossuary.S("street_rat", 2.7f, -4.35f, 60f),
                ossuary.S("web_a", 5.0f, -5.0f, -45f, 2.9f), ossuary.S("web_b", -5.0f, 5.0f, 135f, 2.9f),

                // ---- Catacombs: graves on either hand, and more bones at the end ----
                catacombs.S(Pieces.Bones, Bones, 0f, East), catacombs.S(Pieces.Bones, Bones, 4f, East),
                catacombs.AtWall("coffin", -3.55f, 5.5f, 90f), catacombs.AtWall("gravestone_a", -5.6f, 2.85f, West), catacombs.AtWall("gravestone_c", -5.6f, 3.9f, West),
                catacombs.AtWall("gravestone_d", 3.0f, 5.5f, North), catacombs.AtWall("gravestone_b", 4.15f, 5.7f, North), catacombs.AtWall("stone_casket", 3.55f, -5.3f, South),
                catacombs.AtWall("coffin", -5.5f, -3.35f, 0f), catacombs.S("candle_cluster", 5.25f, 0.8f, 0f), catacombs.S("candle_cluster", 5.27f, -0.95f, 100f), catacombs.S("candle_cluster", -4.95f, 3.4f, 220f),
                catacombs.S(Pieces.Loose, 3.9f, 1.75f, 100f), catacombs.S(Pieces.Loose, -3.9f, -1.3f, -20f), catacombs.S("rat", 3f, -4.2f, 10f), catacombs.S("street_rat", -4.2f, 4.6f, -40f),
                catacombs.S("web_a", -5.0f, 5.0f, 135f, 2.9f), catacombs.S("web_b", 5.0f, 5.0f, -135f, 3.0f), catacombs.S("web_c", -5.0f, -5.0f, 45f, 2.9f),

                // ---- Reliquary: what was holy to those who lie here, and its keeper ----
                reliquary.AtWall("chapel_altar", -3.95f, -5.4f, South), reliquary.On("candle_cluster", -4.5f, -5.5f, 30f), reliquary.On("candle_cluster", -3.4f, -5.52f, 160f),
                reliquary.S("candelabra", -5.2f, -3.35f, 0f), reliquary.AtWall("stone_casket", 3.95f, -5.3f, South), reliquary.S("manhole", 3.4f, -3.4f, 0f),
                reliquary.AtWall("pedestal", 5.6f, -3.0f, East), reliquary.On("bust", 5.6f, -3.0f, -80f), reliquary.AtWall("pedestal", 5.6f, -3.95f, East), reliquary.On("candle_cluster", 5.6f, -3.95f, 20f),
                reliquary.AtWall("statue", 5.1f, 4.0f, East), reliquary.S("candelabra", 4.55f, 2.68f, 20f), reliquary.S("candelabra", 4.55f, 5.3f, 65f), reliquary.S("candle_cluster", 3.95f, 4.0f, 80f), reliquary.S("lectern", -2.3f, -4.9f, 15f),
                reliquary.AtWall("pedestal", 2.9f, 5.6f, North), reliquary.On("bust", 2.9f, 5.6f, 170f), reliquary.AtWall("pedestal", -3.0f, 5.6f, North), reliquary.On("candle_cluster", -3.0f, 5.6f, 0f),
                reliquary.S("carpet", 0f, -2.75f, 0f), reliquary.S("web_a", 5.0f, -5.0f, -45f, 2.9f), reliquary.S("web_b", -5.0f, 5.0f, 135f, 3.0f),

                // ---- The tunnels between them: what was dropped, and what lives on it ----
                toOssuary.S(Pieces.Loose, 2.3f, -0.75f, 10f), toOssuary.S("rat", -2.4f, 0.9f, 80f), underOssuary.S(Pieces.Loose, 0.7f, -1.9f, 95f), underOssuary.S("street_rat", -0.9f, 2.6f, 20f),
                toCache.S("rat", 1.4f, -1.05f, -70f), underCistern.S("rat", -0.95f, -2.1f, 15f), underCache.S("street_rat", 0.95f, 1.2f, 170f), toCells.S(Pieces.Loose, -1.8f, 0.8f, 185f),
                toFlooded.S("rat", 2.6f, 0.95f, 100f), toCatacombs.S(Pieces.Loose, 1.2f, -0.8f, 5f), toCatacombs.S("street_rat", -2.9f, 0.9f, 70f), toSewer.S("rat", 1.0f, 1.7f, 200f),
                toReliquary.S(Pieces.Loose, -0.75f, 0.6f, 100f),

                // ---- Behind the gates: what waits under the hatch to be carried up, a light somebody left on the fallen stair, and the candles of those who go to pray ----
                hatch.S("wine_barrel", -1.05f, 4.93f, 0f), hatch.S("wine_barrel", -0.93f, 4.05f, 90f), hatch.On("lantern_lit", -1.03f, 4.9f, 20f), hatch.S("crate", 0.75f, 4.99f, 3f), hatch.S("crate", 0.72f, 4.97f, -5f, 0.6f),
                hatch.S("crate_long", 1.1f, 3.98f, 0f), hatch.S("sack", 1.08f, 2.92f, 80f), hatch.S("basket", -1.2f, 3.2f, 0f), hatch.S("rat", 0.35f, 4.2f, 200f), hatch.S("web_b", 1.1f, 5.1f, -135f, 2.1f),
                stair.S("lantern_lit", -1.14f, 2.3f, 15f, 0.34f), stair.S("bucket_wide", -1.12f, 1.45f, 0f),
                steps.S("candle_cluster", -1.28f, 2.48f, 0f, 0.465f), steps.S("candle_cluster", 1.3f, 2.79f, 120f, 0.62f), steps.S("candle_cluster", -1.3f, 3.41f, 60f, 0.93f), steps.S("candle_cluster", 1.27f, 4.03f, 200f, 1.24f),
                steps.S("candle_cluster", -1.28f, 4.34f, 310f, 1.395f), steps.S("candlestand", -1.2f, 5.95f, 0f, 1.86f), steps.S("candlestand", 1.2f, 5.95f, 40f, 1.86f),
            };
        }

        /// <summary>The water on the floors.</summary>
        public static PuddleSpot[] Puddles(Func<int, int, float, float, Vector3> at)
        {
            Room cistern = new Room(at, 0, 2), cells = new Room(at, 2, 0), flooded = new Room(at, 2, 4), sewer = new Room(at, 4, 2), undercroft = new Room(at, 2, 2);
            Room toCache = new Room(at, 0, 3), underCistern = new Room(at, 1, 2), underCache = new Room(at, 1, 4), toFlooded = new Room(at, 2, 3), toCatacombs = new Room(at, 2, 5), toSewer = new Room(at, 3, 2);
            return new[]
            {
                // It runs out of the drain and stands before it.
                sewer.Water(0.1f, -4.35f, 3.4f, 20f, 0), sewer.Water(-1.7f, -3.4f, 2.2f, 130f, 1), sewer.Water(1.9f, -3.9f, 1.9f, -60f, 2), sewer.Water(0.5f, 0.9f, 2.0f, 200f, 3), sewer.Water(3.7f, 2.7f, 1.7f, 45f, 1),
                // From the basin, and from the drain beside it.
                cistern.Water(-0.5f, 4.1f, 3.0f, 100f, 0), cistern.Water(1.6f, 3.6f, 2.4f, 10f, 2), cistern.Water(4.5f, 3.5f, 3.0f, -80f, 1), cistern.Water(3.9f, 1.1f, 2.0f, 60f, 3), cistern.Water(-4.0f, -2.6f, 2.2f, 150f, 1), cistern.Water(-1.1f, 0.2f, 1.9f, 220f, 3),
                // More water than floor.
                flooded.Water(0f, -4.1f, 3.8f, 0f, 0), flooded.Water(-2.6f, -3.0f, 3.2f, 70f, 2), flooded.Water(2.9f, -3.6f, 3.0f, 160f, 1), flooded.Water(0.3f, -0.9f, 3.6f, 240f, 0), flooded.Water(-3.9f, 0.1f, 3.0f, 30f, 3),
                flooded.Water(3.9f, -0.6f, 3.2f, 110f, 1), flooded.Water(0.2f, 2.3f, 3.2f, 300f, 2), flooded.Water(-2.9f, 3.6f, 2.8f, 15f, 1), flooded.Water(3.4f, 3.3f, 3.0f, 200f, 0), flooded.Water(0.4f, 4.6f, 2.4f, 80f, 3),
                cells.Water(3.5f, 1.1f, 2.0f, 40f, 2), cells.Water(-0.4f, -4.3f, 1.9f, 100f, 1), cells.Water(0.15f, -5.2f, 2.6f, 190f, 0), undercroft.Water(0.4f, -4.2f, 2.0f, 10f, 3), undercroft.Water(3.9f, -1.4f, 1.8f, 250f, 1),
                // The tunnels are lowest in their middles.
                toSewer.Water(0.2f, 3.6f, 2.6f, 90f, 1), toSewer.Water(-0.3f, -1.4f, 2.8f, 10f, 0), toFlooded.Water(-2.9f, 0.1f, 2.6f, 0f, 2), toFlooded.Water(1.1f, -0.2f, 3.0f, 95f, 0), toFlooded.Water(4.2f, 0.2f, 2.6f, 200f, 1),
                underCistern.Water(0.1f, 2.7f, 2.7f, 60f, 2), underCistern.Water(-0.2f, -2.4f, 2.3f, 170f, 3), underCache.Water(0.2f, -2.9f, 2.7f, 20f, 1), underCache.Water(-0.2f, 1.3f, 2.2f, 120f, 2),
                toCache.Water(-1.6f, 0.2f, 2.5f, 80f, 3), toCatacombs.Water(-3.4f, 0f, 2.8f, 10f, 1), toCatacombs.Water(-0.4f, 0.3f, 2.2f, 150f, 2),
            };
        }

        /// <summary>The ids of what was made for these rooms (see the editor's makers of the same names).</summary>
        public static class Pieces
        {
            public const string Bones = "bone_wall", Loose = "bones_loose", Cell = "cell", Drain = "drain_grate", Basin = "basin", Casks = "cask_rack";
        }
    }
}
