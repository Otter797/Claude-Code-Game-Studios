using System.Collections.Generic;
using Gravelight.Game;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>
    /// Where the manor's furniture and decor stand by default (ids are the decor catalogue's).
    /// Most of it hugs the walls, clear of doors, chests and loot; what stands out in a room leaves lanes
    /// of a metre and a half or more round it and an open place to fight in (WalkableMapsTests walks them all).
    /// Yaw 0 faces +Z, so a piece on the north wall (max z) is turned 180.
    /// </summary>
    public static class ManorDecor
    {
        /// <summary>Raised whenever <see cref="Default"/> changes, so the map builder refreshes saved layouts.</summary>
        public const int Version = 30;

        private static DecorSpot S(string id, float x, float z, float yaw, float y = 0f) => new DecorSpot(id, x, z, yaw, y);
        private static DecorSpot On(string id, float x, float z, float yaw) => new DecorSpot(id, x, z, yaw, 0f, true);
        private static DecorSpot AtWall(string id, float x, float z, float yaw) => new DecorSpot(id, new Vector3(x, 0f, z), yaw, false, true);
        private static DecorSpot InCorner(string id, float x, float z, float yaw) => new DecorSpot(id, new Vector3(x, 0f, z), yaw, false, false, true);

        // The ground outside lies this much under the floor of the house, metres.
        private const float Outside = -0.03f;

        // What stands outside one of the gates (see WaysOut). Places are given from the gate: x to the right of whoever stands before it, z on out of it, and a thing of yaw 0 looks that way too.
        private readonly struct Gate
        {
            private readonly Vector3 _at;
            private readonly float _out;
            public Gate(float x, float z, float outward) => (_at, _out) = (new Vector3(x, 0f, z), outward);

            private Vector3 At(float x, float y, float z) => _at + Quaternion.Euler(0f, _out, 0f) * new Vector3(x, y, z);
            public DecorSpot S(string id, float x, float z, float yaw, float y = Outside) => new DecorSpot(id, At(x, y, z), yaw + _out);
            public DecorSpot On(string id, float x, float z, float yaw) => new DecorSpot(id, At(x, 0f, z), yaw + _out, rest: true);
            public PuddleSpot Water(float x, float z, float size, float yaw, int shape, float y) => new PuddleSpot(At(x, y, z), size, yaw + _out, shape);
        }

        private static readonly Gate Lane = new Gate(-32f, -20f, -90f), Tunnel = new Gate(-32f, -4f, -90f), Yard = new Gate(0f, 10f, 0f), Terrace = new Gate(32f, -22f, 90f);

        /// <summary>The manor's decor.</summary>
        public static DecorSpot[] Default()
        {
            var all = new List<DecorSpot>(House());
            all.AddRange(BehindTheGates());
            return all.ToArray();
        }

        /// <summary>The water that stands on the ground: in the gutter of the lane, and in the passage under the crypt.</summary>
        public static PuddleSpot[] Puddles() => new[]
        {
            Lane.Water(-0.35f, 1.85f, 2.6f, 20f, 1, -0.07f), Lane.Water(0.9f, 2.9f, 1.8f, 100f, 0, -0.09f), Tunnel.Water(0.15f, 4.7f, 1.7f, 40f, 2, Outside),
        };

        // What one sees through the gates. It stops nobody: the gates do.
        private static DecorSpot[] BehindTheGates()
        {
            var all = new List<DecorSpot>
            {
                // ---- The lane behind the Servants' Gate: what the houses across it have put out ----
                Lane.S("wine_barrel", 2.16f, 4.2f, 10f, -0.045f), Lane.S("crate", 4.98f, 4.24f, 176f, -0.045f), Lane.On("basket", 4.86f, 4.24f, 40f), Lane.S("sack", 1.22f, 4.29f, 8f, -0.045f),
                Lane.S("crate_long", -4.77f, 4.38f, 90f, -0.045f), Lane.S("bucket_tall", -2.4f, 4.42f, 0f, -0.045f), Lane.S("rat", 0.85f, 3.65f, -70f, -0.045f),

                // ---- The passage out of the crypt: somebody still brings the dead a light ----
                Tunnel.S("candle_cluster", 0.68f, 3.2f, 0f), Tunnel.S("bones_loose", -0.56f, 5.0f, 60f), Tunnel.S("street_rat", 0.42f, 5.35f, -110f),

                // ---- The churchyard ----
                Yard.S("iron_gate", 0f, 12.4f, 180f, -0.05f), Yard.S("candle_cluster", -1.5f, 4.35f, 30f, WaysOut.YardGround(-1.5f, 4.35f)), Yard.S("lantern_lit", 1.25f, 11.75f, 20f, WaysOut.YardGround(1.25f, 11.75f)),

                // ---- The terrace: a statue in the moon, a seat out of it, and what somebody has left who went down the rope ----
                Terrace.S("statue", 4.75f, 2.3f, 205f), Terrace.S("bench", -5.4f, 2.1f, 90f), Terrace.S("sack", 0.3f, 3.0f, 60f), Terrace.S("lantern_lit", 1.5f, 3.05f, 200f),
            };
            foreach ((string stone, float x, float z, float yaw) in WaysOut.Graves) all.Add(Yard.S(stone, x, z, yaw, WaysOut.YardGround(x, z + 0.1f) - 0.07f));
            return all.ToArray();
        }

        private static DecorSpot[] House() => new[]
        {
            // ---- Gatehouse (open yard): a smithy, the gate's arms, and what the house burns ----
            S("forge", 4.62f, -33.4f, -90f), S("anvil", 3.4f, -36.0f, 20f), S("grindstone", 5.0f, -38.3f, 0f),
            S("quench_trough", 5.1f, -36.2f, 0f), S("workbench", -4.97f, -35.2f, 90f),
            On("smith_hammers", -4.75f, -34.8f, 30f), On("war_hammer_flat", -4.75f, -35.7f, 70f),
            S("weapon_rack", -5.05f, -38.2f, 90f), S("war_banner", 2.85f, -31.2f, 180f), S("stone_heap", -4.95f, -32.8f, 90f),
            S("bucket_tall", 3.9f, -37.6f, 0f),
            S("chopping_block", 1.4f, -40.7f, 0f), On("axe_struck", 1.32f, -40.85f, 30f),
            AtWall("firewood", 2.75f, -41.3f, 0f), S("rocks_moss_a", 4.8f, -31.15f, 0f),
            AtWall("sack", -2.95f, -41.2f, 10f), S("sack", -1.95f, -41.0f, -35f), S("bucket_wide", -5.12f, -40.12f, 20f),
            // The watchman's light: without it the chest in that corner stood in the dark.
            S("stool_folding", -5.22f, -39.43f, 80f), On("lantern_lit", -5.22f, -39.43f, 60f),
            S("cloth_red", -4.6f, -30.5f, 180f, 1.5f),

            // ---- Great Hall: two long tables either side of the way from door to door ----
            S("carpet", 0f, -24.6f, 0f), S("carpet", 0f, -18f, 0f), S("carpet", 0f, -11.4f, 0f),
            S("chandelier", 0f, -24.6f, 0f, 3.1f), S("chandelier", 0f, -18f, 0f, 3.1f), S("chandelier", 0f, -11.4f, 0f, 3.1f),
            S("feast_table", -3.4f, -15.5f, 90f), S("feast_bench", -2.77f, -15.45f, 90f), S("feast_bench", -4.04f, -15.6f, 92f),
            On("table_candle", -3.4f, -14.85f, 0f), On("table_candle", -3.38f, -16.25f, 40f), On("goblets", -3.42f, -15.5f, 30f),
            On("plate_carved", -3.14f, -15.05f, 0f), On("tavern_plate", -3.66f, -15.75f, 0f), On("bowl_b", -3.5f, -16.65f, 60f), On("jug", -3.3f, -14.4f, 120f),
            S("feast_table", -3.4f, -18.6f, 90f), S("feast_bench", -2.76f, -18.65f, 89f), S("feast_bench", -4.03f, -18.55f, 90f),
            On("table_candle", -3.42f, -18.0f, 10f), On("candle_cluster", -3.38f, -19.35f, 80f), On("tavern_mug", -3.15f, -18.3f, 200f),
            On("tavern_mug", -3.68f, -18.85f, 20f), On("tavern_plate", -3.13f, -18.75f, 0f), On("tavern_bottle", -3.5f, -17.55f, 0f), On("cutting_board", -3.4f, -19.8f, 84f),
            S("feast_table", 3.4f, -15.5f, 90f), S("feast_bench", 2.77f, -15.5f, 91f), S("feast_bench", 4.03f, -15.45f, 90f),
            On("table_candle", 3.4f, -15.05f, 0f), On("candle_cluster", 3.42f, -16.3f, -70f), On("plate_carved", 3.14f, -15.45f, 0f),
            On("tavern_plate", 3.67f, -15.7f, 0f), On("tavern_mug", 3.16f, -14.75f, 160f), On("jug", 3.5f, -14.4f, 40f), On("bowl_b", 3.3f, -16.7f, 0f),
            S("feast_table", 3.4f, -18.6f, 90f), S("feast_bench", 2.76f, -18.6f, 90f), S("feast_bench", 4.09f, -18.7f, 86f),
            On("table_candle", 3.42f, -18.05f, 20f), On("table_candle", 3.38f, -19.45f, 0f), On("goblets", 3.42f, -18.75f, -40f),
            On("tavern_plate", 3.13f, -18.35f, 0f), On("plate_carved", 3.66f, -19.0f, 0f), On("tavern_bottle", 3.32f, -19.85f, 0f), On("tavern_mug", 3.68f, -17.6f, 10f),
            // The house's arms: on cloths behind the armour and beside the doors, on shields, and over the fire.
            S("cloth_red", -2.85f, -6.5f, 180f, 1.4f), S("cloth_red", 2.85f, -6.5f, 180f, 1.4f), S("cloth_red", -3.2f, -29.5f, 0f, 1.4f), S("cloth_red", 3.2f, -29.5f, 0f, 1.4f),
            S("cloth_green", -11.5f, -9.4f, 90f, 1.4f), S("cloth_green", -11.5f, -26.4f, 90f, 1.4f), S("cloth_green", 11.5f, -13.6f, -90f, 1.4f), S("cloth_red", 11.5f, -26.4f, -90f, 1.4f),
            S("cloth_green", -9.2f, -29.5f, 0f, 1.4f), S("trophy", -11.5f, -17.6f, 90f, 2.55f),
            S("wall_shield", -11.5f, -14.7f, 90f, 2.0f), S("wall_shield", -11.5f, -13.3f, 90f, 2.0f), S("wall_shield", 7.5f, -29.5f, 0f, 2.0f), S("wall_shield", 9.0f, -6.5f, 180f, 2.7f),
            // The hearth, with its wood, and two chairs drawn up to it.
            S("fireplace", -11.06f, -17.6f, 90f), AtWall("firewood", -11.3f, -15.95f, 90f),
            S("chair_wood", -9.1f, -16.9f, -110f), S("chair_medieval", -9.15f, -18.35f, -68f),
            AtWall("throne", -5.5f, -7.1f, 180f), S("armour", -2.7f, -6.9f, 180f), S("armour", 2.7f, -6.9f, 180f), AtWall("gothic_cabinet", 9.0f, -7.0f, 180f),
            S("table_long", -10.9f, -14f, 90f), S("chair_medieval", -9.9f, -13.3f, -90f), S("chair_medieval", -9.9f, -14.8f, -90f),
            On("goblets", -10.9f, -13.5f, 20f), On("jug", -10.9f, -14.4f, 0f), On("tavern_plate", -10.8f, -14.9f, 0f),
            S("table_long", 10.9f, -16f, 90f), S("chair_medieval", 9.9f, -15.3f, 90f), S("chair_medieval", 9.9f, -16.8f, 90f),
            On("tavern_mug", 10.8f, -15.4f, 0f), On("tavern_bottle", 10.9f, -16.2f, 0f), On("brass_pot", 10.9f, -16.8f, 0f),
            S("candelabra", 11f, -27.5f, 0f), S("candelabra", -11f, -24.5f, 0f), S("candelabra", 11f, -8.6f, 0f),
            S("mirror", 11.85f, -19.4f, -90f, 1.2f), S("frame_wide", -8f, -6.5f, 180f, 1.5f), AtWall("bench", -9.2f, -29.2f, 0f),
            // The guards' corner.
            AtWall("weapon_rack", 9.2f, -29.0f, 0f), S("oak_table", 7.9f, -26.2f, 8f), S("stool_rough", 7.3f, -25.35f, 12f), S("stool_rough", 8.6f, -25.5f, -14f), S("stool_rough", 7.9f, -27.05f, 4f),
            On("candle_cluster", 8.0f, -26.2f, 30f), On("tavern_mug", 7.45f, -25.95f, 190f), On("tavern_mug", 8.45f, -26.1f, 120f), On("jug", 7.5f, -26.4f, 0f), On("tavern_plate", 8.25f, -26.45f, 0f),
            S("web_a", -11.4f, -29.4f, 45f, 3.2f), S("web_b", 11.4f, -29.4f, -45f, 3.3f),

            // ---- Portrait Gallery: a run of carpets down its length, and seats in the middle to look from ----
            // (Pictures hang 1.2 m or more from the wall torches, which stand at the quarter points of each wall:
            // x = 17 and 27 here, x = -6 and 6 on the Great Hall's north wall. DecorTests holds them to it.)
            S("carpet", 16.1f, -22f, 90f), S("carpet", 22f, -22f, 90f), S("carpet", 27.9f, -22f, 90f), S("chandelier", 22f, -22f, 0f, 3.15f),
            // Those who lived here, with a fourth of them over the hole in the wall at x = 17; between them two landscapes and the arms
            // of the house. No picture hangs here twice.
            S("frame_old_man", 14.8f, -25.5f, 0f, 1.25f), S("frame_prayer_book", 20f, -25.5f, 0f, 1.25f), S("frame_wide", 23f, -25.5f, 0f, 1.4f),
            S("cloth_green", 25.2f, -25.5f, 0f, 1.4f), S("frame_fancy", 14.9f, -18.5f, 180f, 1.4f), S("cloth_red", 23f, -18.5f, 180f, 1.4f),
            S("frame_red_hat", 28.6f, -18.5f, 180f, 1.25f),
            // By each of them candles to see them by.
            S("candelabra", 15.6f, -25.1f, 0f), S("candelabra", 20.5f, -25.1f, 0f), S("candelabra", 29.1f, -18.9f, 0f),
            AtWall("bench", 16.5f, -18.9f, 180f), S("bench", 16.1f, -21.73f, 0f), S("bench", 16.1f, -22.27f, 180f), S("feast_bench", 27.9f, -22.1f, 0f),
            InCorner("pedestal", 13.2f, -19f, 0f), On("bust", 13.2f, -19f, 150f), S("statue", 30.35f, -19.65f, -135f),
            AtWall("pedestal", 29f, -25.1f, 0f), On("bust", 29f, -25.1f, -20f), AtWall("pedestal", 21.55f, -25.1f, 0f), On("vase_antique", 21.55f, -25.1f, 0f),
            AtWall("pedestal", 18.5f, -25.1f, 0f), On("vase_antique", 18.5f, -25.1f, 70f), AtWall("candelabra", 13.0f, -25.0f, 0f),

            // ---- Library: rows of shelves on the south-west, a table to read at on the south-east ----
            S("bookcase_tall", 15.3f, -17.25f, 0f), S("bookcase_tall", 16.7f, -17.25f, 0f), S("bookcase_tall", 18.1f, -17.25f, 0f),
            S("bookshelf_worn", 19.9f, -17.2f, 0f), S("bookcase_tall", 21.7f, -17.25f, 0f), S("bookcase_tall", 23.0f, -17.25f, 0f), S("bookcase_tall", 29f, -17.25f, 0f),
            S("bookcase_tall", 31.25f, -15.6f, -90f), S("bookcase_tall", 31.25f, -14.2f, -90f), S("bookcase_tall", 31.25f, -12.8f, -90f),
            S("bookcase_tall", 31.25f, -7.2f, -90f), S("bookshelf_worn", 31.2f, -5.5f, -90f), S("bookcase_tall", 28.4f, -2.75f, 180f),
            S("bookcase_tall", 12.75f, -14.6f, 90f), S("bookcase_tall", 12.75f, -13.2f, 90f),
            S("bookcase_tall", 15.4f, -15.15f, -90f), S("bookcase_tall", 15.4f, -14.11f, -90f), S("bookcase_tall", 15.4f, -13.07f, -90f),
            S("bookcase_tall", 15.8f, -15.15f, 90f), S("bookcase_tall", 15.8f, -14.11f, 90f), S("bookcase_tall", 15.8f, -13.07f, 90f),
            S("bookcase_tall", 18.0f, -15.15f, -90f), S("bookcase_tall", 18.0f, -14.11f, -90f), S("bookcase_tall", 18.0f, -13.07f, -90f),
            S("bookcase_tall", 18.4f, -15.15f, 90f), S("bookcase_tall", 18.4f, -14.11f, 90f), S("bookcase_tall", 18.4f, -13.07f, 90f),
            S("bookcase_tall", 20.6f, -15.15f, -90f), S("bookcase_tall", 20.6f, -14.11f, -90f), S("bookcase_tall", 20.6f, -13.07f, -90f),
            S("bookcase_tall", 21.0f, -15.15f, 90f), S("bookcase_tall", 21.0f, -14.11f, 90f), S("bookcase_tall", 21.0f, -13.07f, 90f),
            S("book_pile_b", 16.25f, -15.3f, 40f), S("book_pile_a", 20.15f, -13.3f, 10f), S("book_pile_c", 18.85f, -14.6f, -25f),
            S("gothic_cabinet", 13.0f, -6.6f, 90f), S("bookcase_small", 12.9f, -4.6f, 90f),
            // (The desk's low edge is its front, where the chair is; the flat shelf along its back holds what must stand upright.)
            S("writing_desk", 18f, -9f, 180f), S("chair_medieval", 18f, -9.9f, 0f), On("table_candle", 17.85f, -8.65f, 0f),
            On("globe", 17.5f, -8.65f, 0f), On("book_pile_a", 18.45f, -9.05f, 20f), On("hourglass", 18.15f, -8.65f, 0f),
            S("lectern", 15f, -4.5f, 135f), S("candlestand", 12.95f, -2.95f, 0f), S("candlestand", 29.5f, -8.8f, 0f),
            S("gothic_table", 26.5f, -6.5f, 0f), S("chair_wood", 26.5f, -7.6f, 0f), On("table_candle", 26.3f, -6.4f, 0f), On("book_pile_c", 26.8f, -6.6f, 70f),
            S("carpet", 26.9f, -12.5f, 90f), S("oak_table", 26.9f, -12.5f, 0f), On("table_candle", 26.95f, -12.45f, 0f), On("book_pile_a", 26.4f, -12.35f, 25f), On("book_pile_b", 27.45f, -12.6f, -15f),
            S("chair_medieval", 26.5f, -11.75f, 180f), S("chair_medieval", 27.4f, -11.65f, 170f), S("chair_medieval", 26.45f, -13.25f, 0f), S("chair_medieval", 27.35f, -13.35f, -12f),
            S("book_pile_b", 29.6f, -4.4f, 15f), S("book_pile_c", 13.6f, -8.3f, 60f), S("carpet", 22f, -9.6f, 0f), S("chandelier", 22f, -10f, 0f, 3.15f),

            // ---- Servants' Wing: a kitchen with its hearth on the north wall, a table to eat at, beds on the south ----
            S("fireplace", -21.5f, -14.94f, 180f), S("cauldron", -22.6f, -15.85f, 20f), AtWall("firewood", -19.95f, -14.8f, 180f),
            AtWall("kitchen_table", -18f, -15.1f, 180f), On("brass_pot", -18.46f, -15.02f, 0f), On("brass_pan", -18.1f, -14.97f, 90f),
            On("cutting_board", -18.08f, -15.22f, 6f), On("ceramic_pot", -17.66f, -15.08f, 0f), AtWall("wash_tub", -15.4f, -15.2f, 180f),
            S("shelves", -23.2f, -14.75f, 180f), On("jug", -23.2f, -14.75f, 30f), S("cabinet", -29.6f, -14.9f, 180f), On("bowl_b", -29.35f, -14.9f, 0f), S("cabinet_tall", -31f, -15.1f, 180f),
            S("bucket_tall", -31.2f, -17.2f, 0f), S("bucket_wide", -30.9f, -18f, 30f), S("broom", -31.51f, -16.3f, 90f),
            S("sack", -12.86f, -17.6f, 0f), S("sack", -14.15f, -17.35f, 35f), S("sack", -15.6f, -25.05f, 20f), S("stool", -19.2f, -16.3f, 0f), S("chair_plain", -16.6f, -16.2f, 180f),
            S("feast_table", -17f, -19.4f, 0f), S("feast_bench", -17.05f, -18.77f, 0f), S("feast_bench", -16.95f, -20.05f, -2f),
            On("table_candle", -17.6f, -19.4f, 0f), On("table_candle", -16.2f, -19.42f, 30f), On("bowl_b", -16.9f, -19.4f, 0f), On("tavern_plate", -17.3f, -19.13f, 0f),
            On("tavern_plate", -16.5f, -19.68f, 0f), On("tavern_mug", -17.0f, -19.1f, 90f), On("tavern_mug", -16.75f, -19.72f, 0f), On("jug", -18.05f, -19.5f, 200f), On("cutting_board", -15.85f, -19.3f, 75f),
            S("bed_plain", -27.6f, -24.8f, 90f), S("bed_plain", -24f, -24.8f, 90f), S("bed_plain", -22.05f, -24.55f, 0f), AtWall("nightstand", -25.8f, -25.2f, 0f), On("table_candle", -25.8f, -25.2f, 0f),
            S("wardrobe", -17f, -24.97f, 0f), S("gothic_bed", -14.2f, -24.4f, 180f),
            S("spinning_wheel", -30.6f, -23.0f, 60f), S("stool", -29.75f, -22.5f, 60f), S("basket", -13.4f, -22.2f, 20f), S("crate", -13.2f, -16.2f, 15f),

            // ---- Crypt: two rows of tombs, their feet to the way down the middle ----
            S("stone_casket", -28.6f, -9.7f, 90f), S("stone_casket_broken", -23.4f, -9.7f, 90f), S("stone_casket_cracked", -20.0f, -9.7f, 90f), S("coffin", -16.7f, -9.6f, 4f),
            S("stone_casket_cracked", -27.5f, -2.3f, -90f), S("stone_casket", -24.1f, -2.3f, -90f), S("stone_casket_broken", -20.7f, -2.3f, -90f), S("coffin", -15.8f, -2.2f, 184f),
            On("candle_cluster", -28.6f, -9.4f, 20f), On("candle_cluster", -20.0f, -10.0f, 200f), On("candle_cluster", -24.1f, -2.0f, 0f), S("candle_cluster", -26.5f, -1.5f, 60f),
            S("candlestand", -22.2f, -8.2f, 0f), S("candlestand", -22.4f, -3.7f, 40f), S("stone_heap", -19.4f, -3.5f, 25f),
            S("stone_casket", -13.1f, -8f, -90f), S("stone_casket_broken", -13.1f, -3.5f, -90f), S("stone_casket_cracked", -28.9f, -12.9f, 0f),
            S("coffin", -19.5f, -13.1f, 90f), S("coffin", -16f, -13.1f, 90f),
            S("gravestone_a", -31.3f, -11.5f, 90f), S("gravestone_b", -31.3f, -9.8f, 90f), S("gravestone_c", -31.3f, -8f, 90f),
            S("gravestone_d", -31.3f, -0.6f, 90f), S("gravestone_e", -31.2f, 1f, 90f),
            S("wall_alcove", -22f, 1.5f, 180f), S("candelabra", -24.4f, 1.2f, 0f), S("candelabra", -19.6f, 1.2f, 0f),
            S("statue", -13.62f, -11f, -60f), S("web_a", -31.4f, 1.4f, 135f, 3.2f), S("web_c", -12.6f, -13.4f, -45f, 3.3f),
            S("candle_cluster", -13.3f, -5.75f, 100f), S("candle_cluster", -22f, -13.2f, 0f),
            S("rocks_moss_b", -30.8f, -13.1f, 0f), S("stone", -13.05f, -0.6f, 40f), S("street_rat", -30.4f, -6.6f, 30f),

            // ---- Chapel ----
            // (Two pews side by side in each row; the aisle between stays open.)
            S("carpet", 0f, -2.2f, 0f), S("carpet", 0f, 3.4f, 0f),
            S("pew", -6.72f, -3.4f, 0f), S("pew", -5.27f, -3.4f, 0f), S("pew", -6.72f, -1.9f, 0f), S("pew", -5.27f, -1.9f, 0f),
            S("pew", -6.72f, -0.4f, 0f), S("pew", -5.27f, -0.4f, 0f), S("pew", -6.72f, 1.1f, 0f), S("pew", -5.27f, 1.1f, 0f),
            S("pew", -6.72f, 2.6f, 0f), S("pew", -5.27f, 2.6f, 0f),
            S("pew", 5.27f, -2.3f, 0f), S("pew", 6.72f, -2.3f, 0f), S("pew", 5.27f, -0.8f, 0f), S("pew", 6.72f, -0.8f, 0f),
            S("pew", 5.27f, 0.7f, 0f), S("pew", 6.72f, 0.7f, 0f),
            S("chapel_altar", 2.55f, 9.05f, 180f), On("candleholders", 2.55f, 9.1f, 180f), S("candelabra", -1.8f, 9.2f, 0f), S("candelabra", 4.6f, 9.1f, 0f),
            S("candlestand", -2.3f, 6.7f, 20f), S("candlestand", 2.3f, 6.7f, -20f), S("candle_cluster", -5.35f, 9.0f, 0f), S("candle_cluster", -2.75f, 8.9f, 120f), S("candle_cluster", -7.2f, 6.9f, 50f),
            S("cloth_chapel", -2.6f, 9.5f, 180f, 1.5f), S("cloth_chapel", 2.6f, 9.5f, 180f, 1.5f), S("cloth_chapel", -7.5f, 1.1f, 90f, 1.5f), S("cloth_chapel", 7.5f, 0.1f, -90f, 1.5f),
            S("lectern", -6.6f, 5.4f, 150f), S("statue", 6.35f, -4.35f, -45f),
            S("cloth_chapel", -7.5f, 4f, 90f, 1.5f), S("web_b", -7.4f, -5.4f, 45f, 3.3f),

            // ---- Treasury: everything along its walls; whoever guards it needs the middle ----
            S("carpet", 20f, 6f, 0f), S("armour", 18.05f, 13.1f, 180f), S("armour", 21.95f, 13.1f, 180f),
            S("cloth_red", 18.0f, 13.5f, 180f, 1.5f), S("cloth_red", 22.0f, 13.5f, 180f, 1.5f), S("cloth_green", 12.5f, 7.7f, 90f, 1.5f), S("cloth_green", 27.5f, 6.0f, -90f, 1.5f),
            S("wall_shield", 22.5f, -1.5f, 0f, 2.0f), S("wall_shield", 27.5f, 12.2f, -90f, 2.0f),
            S("pedestal", 17.2f, 2.4f, 0f), On("bust", 17.2f, 2.4f, 20f), S("pedestal", 22.8f, 2.4f, 0f), On("vase_antique", 22.8f, 2.4f, 0f),
            S("pedestal", 17.2f, 10.5f, 180f), On("vase_antique", 17.2f, 10.5f, 0f), S("pedestal", 22.8f, 10.5f, 180f), On("bust", 22.8f, 10.5f, 200f),
            AtWall("iron_chest", 27.2f, 4f, -90f), S("gothic_cabinet", 27.0f, 1.5f, -90f), S("weapon_rack", 27.05f, 10f, -90f), AtWall("gothic_cabinet", 25.0f, -1.0f, 0f),
            S("counting_table", 13.6f, 2.4f, 90f), On("scales", 13.6f, 2.1f, 0f), On("ornate_box", 13.6f, 2.8f, 30f), On("table_candle", 13.6f, 3.2f, 0f), S("chair_medieval", 12.76f, 2.5f, 90f),
            S("coin_pile", 26.6f, 7.4f, 0f), S("coin_pile", 14.4f, 0.2f, 60f), S("armour", 13.1f, -0.9f, 45f),
            InCorner("pedestal", 26.9f, 12.6f, 0f), On("crystal_ball", 26.9f, 12.6f, 0f), S("candlestand", 13f, 9.4f, 0f),
            AtWall("treasure_chest", 27.0f, 6.0f, -90f), S("drawers_old", 12.9f, 8.1f, 90f), On("horse_statue", 12.9f, 8.1f, 90f),
        };
    }
}
