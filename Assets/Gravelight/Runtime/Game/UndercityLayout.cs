using System;
using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// The first map under the city: nine rooms joined by tunnels on a 12 m grid. The rooms are
    /// "Modular Dungeon" kit pieces and the tunnels are built from the "Underground Dungeon Kit". Writes a <see cref="ManorConfig"/> (rooms, doors, exits, kit tiles,
    /// chests, enemies, loot, dressing) from a text plan, so the manor's builder, navigation,
    /// lighting and raid loop all work on it unchanged.
    /// </summary>
    public static class UndercityLayout
    {
        /// <summary>Metres per grid cell (the kit's room size).</summary>
        public const float Cell = 12f;
        /// <summary>Width of every opening between pieces, metres.</summary>
        public const float Opening = 4f;
        /// <summary>Distance from a room's centre to the brick of its walls. (Only the stone beside its openings stands further in, by 0.4 m.)</summary>
        private const float Wall = Cell * 0.5f;
        /// <summary>How far off a wall the spot of a chest lies: its lid needs room behind it to swing back.</summary>
        private const float ChestOff = 0.65f;
        /// <summary>How far off a wall the spot of loot that hangs on it lies: its back then rests just proud of the bricks.</summary>
        private const float Hung = Loot.LootBuilder.WallBehind + 0.02f;
        /// <summary>The same for the vault's door.</summary>
        private const float VaultOff = Loot.LootBuilder.VaultBack + 0.02f;

        /// <summary>R room, H tunnel, S start room, X exit beside a room, . solid rock. First row is north.</summary>
        public static readonly string[] Plan =
        {
            "RHRHRX.",
            "H.H.H.X",
            "RHRHRHR",
            "X.H...H",
            "..S..XR",
        };

        private static readonly Dictionary<(int, int), string> RoomNames = new Dictionary<(int, int), string>
        {
            [(0, 0)] = "Ossuary", [(0, 2)] = "Cistern", [(0, 4)] = "Smugglers' Cache",
            [(2, 0)] = "Old Cells", [(2, 2)] = "Undercroft", [(2, 4)] = "Flooded Vault", [(2, 6)] = "Catacombs",
            [(4, 2)] = "Sewer Gate", [(4, 6)] = "Reliquary",
        };

        // What each is built of. No two that a tunnel joins are alike, so that one sees where one has got to.
        private static readonly Dictionary<(int, int), StoneKind> RoomStones = new Dictionary<(int, int), StoneKind>
        {
            [(0, 0)] = StoneKind.Limewashed, [(0, 2)] = StoneKind.Plaster, [(0, 4)] = StoneKind.Brick,
            [(2, 0)] = StoneKind.Rubble, [(2, 2)] = StoneKind.Blocks, [(2, 4)] = StoneKind.Drowned, [(2, 6)] = StoneKind.Slates,
            [(4, 2)] = StoneKind.Sewer, [(4, 6)] = StoneKind.PaleBlocks,
        };

        // What each way out is called, and what is seen behind its gate.
        private static readonly Dictionary<(int, int), (string name, WayOut behind)> ExitNames = new Dictionary<(int, int), (string, WayOut)>
        {
            [(0, 5)] = ("Smugglers' Hatch", WayOut.Hatch), [(1, 6)] = ("Collapsed Stair", WayOut.FallenStair), [(3, 0)] = ("Cell Drain", WayOut.Drain), [(4, 5)] = ("Reliquary Steps", WayOut.Steps),
        };

        /// <summary>The name used for every tunnel cell.</summary>
        public const string TunnelName = "Tunnels";

        /// <summary>
        /// Fills <paramref name="layout"/> from <see cref="Plan"/>. <paramref name="piece"/> returns the
        /// kit prefab for a hall or room of a shape (null leaves that tile empty, e.g. in tests).
        /// </summary>
        public static void Fill(ManorConfig layout, Func<bool, PieceShape, GameObject> piece = null)
        {
            var plan = new DungeonPlan(Plan);
            (int startRow, int startColumn) = plan.Start ?? (0, 0);
            Vector2 Centre(int row, int column) => new Vector2((column - startColumn) * Cell, (startRow - row) * Cell - 2f * Cell);
            Vector3 At(int row, int column, float dx, float dz)
            {
                Vector2 c = Centre(row, column);
                return new Vector3(c.x + dx, 0f, c.y + dz);
            }

            layout.WallHeight = 6f;
            layout.WallThickness = 0.7f;
            layout.WallFace = Cell * 0.5f - Wall;
            layout.Pillars = new Vector2[0];
            layout.PosternDoors = new ManorOpening[0];
            layout.UnlitRooms = new[] { TunnelName };

            var rooms = new List<ManorRoom>();
            var doors = new List<ManorOpening>();
            var exits = new List<ManorOpening>();
            var behind = new List<WayOut>();
            var tiles = new List<KitTile>();
            foreach (PlannedCell cell in plan.Cells)
            {
                Vector2 c = Centre(cell.Row, cell.Column);
                bool hall = cell.Kind == CellKind.Hall;
                string name = hall ? TunnelName : RoomNames.TryGetValue((cell.Row, cell.Column), out string n) ? n : $"Chamber {cell.Row}-{cell.Column}";
                rooms.Add(new ManorRoom(name, c, new Vector2(Cell, Cell)));
                tiles.Add(new KitTile(piece != null ? piece(hall, cell.Shape) : null, new Vector3(c.x, 0f, c.y), cell.Yaw, hall, cell.Shape,
                    !hall && RoomStones.TryGetValue((cell.Row, cell.Column), out StoneKind stone) ? stone : StoneKind.Mossy));

                // Each door once: the one to the east and the one to the south.
                if ((cell.Openings & CellSides.East) != 0 && (cell.Exits & CellSides.East) == 0)
                    doors.Add(new ManorOpening($"{name} east", c + new Vector2(Cell * 0.5f, 0f), Opening));
                if ((cell.Openings & CellSides.South) != 0 && (cell.Exits & CellSides.South) == 0)
                    doors.Add(new ManorOpening($"{name} south", c + new Vector2(0f, -Cell * 0.5f), Opening));

                AddExit(exits, behind, cell, CellSides.North, c + new Vector2(0f, Cell * 0.5f), (cell.Row - 1, cell.Column));
                AddExit(exits, behind, cell, CellSides.East, c + new Vector2(Cell * 0.5f, 0f), (cell.Row, cell.Column + 1));
                AddExit(exits, behind, cell, CellSides.South, c + new Vector2(0f, -Cell * 0.5f), (cell.Row + 1, cell.Column));
                AddExit(exits, behind, cell, CellSides.West, c + new Vector2(-Cell * 0.5f, 0f), (cell.Row, cell.Column - 1));
            }
            layout.Rooms = rooms.ToArray();
            layout.Doors = doors.ToArray();
            layout.Exits = exits.ToArray();
            layout.WaysOut = behind.ToArray();
            layout.KitTiles = tiles.ToArray();

            layout.PlayerSpawn = At(4, 2, 0f, -2f);
            layout.PlayerYaw = 0f;
            layout.HunterSpawns = new[] { At(4, 2, -3f, -3.5f), At(4, 2, 3f, -3.5f) };
            layout.HunterKind = EnemyKind.Hound;
            layout.ExtraBanditSpawns = new[] { At(2, 2, -3f, -3f), At(2, 2, 3f, -3f) };

            // Chests sit against walls, clear of the 4 m openings in the middle of each side.
            layout.Chests = new[]
            {
                new ChestSpot(At(0, 0, -4f, Wall - ChestOff), 180f),     // Ossuary
                new ChestSpot(At(0, 2, 4f, Wall - ChestOff), 180f),      // Cistern
                new ChestSpot(At(0, 4, -4f, Wall - ChestOff), 180f),     // Smugglers' Cache
                new ChestSpot(At(2, 0, -(Wall - ChestOff), 4f), 90f),    // Old Cells
                new ChestSpot(At(2, 2, -4.5f, Wall - ChestOff), 180f),   // Undercroft
                new ChestSpot(At(2, 4, 4f, -(Wall - ChestOff)), 0f),     // Flooded Vault
                new ChestSpot(At(2, 6, Wall - ChestOff, -4f), -90f),     // Catacombs
                new ChestSpot(At(4, 6, Wall - ChestOff, 0f), -90f),      // Reliquary
            };

            // One to three enemies a room, never the start room or the tunnels.
            layout.Bandits = new[]
            {
                At(2, 2, -3f, 2f), At(2, 2, 3f, 1f),        // Undercroft
                At(0, 0, -2f, -2f), At(0, 0, 2f, 1f),       // Ossuary
                At(0, 2, 0f, 2f),                           // Cistern
                At(0, 4, 2f, 2f), At(0, 4, -2f, -1f),       // Smugglers' Cache (the first sleeps)
                At(2, 0, -2f, 0f), At(2, 0, 2f, -2f),       // Old Cells
                At(2, 4, 0f, 0f),                           // Flooded Vault
                At(2, 6, -2f, 2f), At(2, 6, 2f, -2f),       // Catacombs
                At(4, 6, 0f, 0f),                           // Reliquary
            };
            layout.BanditKinds = new[]
            {
                EnemyKind.Bandit, EnemyKind.Bandit,
                EnemyKind.Skeleton, EnemyKind.Skeleton,
                EnemyKind.Ghoul,
                EnemyKind.Bandit, EnemyKind.Thief,           // the cache's sleeper stays a bandit
                EnemyKind.Cultist, EnemyKind.Thief,
                EnemyKind.Hound,
                EnemyKind.Skeleton, EnemyKind.Cultist,
                EnemyKind.GraveKnight,
            };
            layout.SleepingBandits = new[] { 5 };

            // Every class has something only it can open; the vault and the relic are for anyone.
            layout.LootSpots = new[]
            {
                new LootSpot(LootKind.Safe, "Jailer's strongbox", At(2, 0, 4.3f, -(Wall - 0.65f)), 0f),   // not the cache: the sleeper there is the rogue's too; clear of the torch beside it
                new LootSpot(LootKind.Pickpocket, "Sleeping smuggler", Vector3.zero, 0f),
                new LootSpot(LootKind.TrappedChest, "Trapped coffer", At(2, 0, -(Wall - ChestOff), -4f), 90f),
                new LootSpot(LootKind.HiddenMechanism, "Loose stones", At(2, 4, -4f, -(Wall - Hung)), 0f),
                new LootSpot(LootKind.HiddenMechanism, "Old tapestry", At(2, 2, 4.5f, Wall - Hung), 180f),
                new LootSpot(LootKind.AlchemistSeal, "Alchemist's seal", At(0, 2, -4f, Wall - 0.15f), 180f, false, At(0, 2, 3f, -3f)),
                new LootSpot(LootKind.RitualSkulls, "Ritual skulls", At(0, 0, -(Wall - 0.6f), 0f), 90f, false, At(0, 0, 3f, 3f)),
                new LootSpot(LootKind.PuzzleBox, "Puzzle box", At(2, 6, -3f, -3f), 0f),
                new LootSpot(LootKind.CursedRelic, "Cursed relic", At(0, 0, 3.5f, Wall - 1.2f), 180f),
                new LootSpot(LootKind.RuneVault, "Warded vault", At(4, 6, 0f, -(Wall - VaultOff)), 0f),
            };

            layout.TreasureSpots = new[]
            {
                new TreasureSpot("pewter_tankard", At(4, 2, -4.6f, -4.6f), 0f),      // on the sewer gate crate
                new TreasureSpot("silver_goblet", At(0, 4, 4.6f, -4.6f), 20f),       // on the smugglers' crates
                new TreasureSpot("pearl_necklace", At(0, 4, 3.5f, -4.7f), 0f),
                new TreasureSpot("golden_idol", At(4, 6, -4.6f, 4.6f), 0f),          // on the reliquary crate
                new TreasureSpot("bone_dice", At(2, 0, -4.4f, -4.6f), 0f),           // on the floor of the old cells
                new TreasureSpot("ancient_coin", At(0, 0, -3f, -4.8f), 0f),          // among the ossuary bones
                new TreasureSpot("bronze_bell", At(2, 6, 4.6f, 4.6f), 0f),           // catacombs
                new TreasureSpot("silver_chalice", At(2, 4, 4.5f, 4.5f), 0f),        // flooded vault
            };

            layout.Dressing = new[]
            {
                new DressingSpot(DressingKind.Barrel, At(4, 2, 4.6f, -4.6f), 0f),
                new DressingSpot(DressingKind.Crate, At(4, 2, -4.6f, -4.6f), 15f),
                new DressingSpot(DressingKind.Barrel, At(2, 2, 4.8f, -4.8f), 30f),
                new DressingSpot(DressingKind.Crate, At(0, 4, 4.6f, -4.6f), -10f),
                new DressingSpot(DressingKind.Crate, At(0, 4, 3.5f, -4.7f), 60f),
                new DressingSpot(DressingKind.Barrel, At(0, 2, 4.7f, -4.7f), 0f),
                new DressingSpot(DressingKind.Barrel, At(2, 0, 4.7f, 4.7f), 45f),
                new DressingSpot(DressingKind.Barrel, At(2, 6, -4.7f, -4.7f), 0f),
                new DressingSpot(DressingKind.Crate, At(4, 6, -4.6f, 4.6f), 20f),
            };
            // Every room is the same kit piece, so each is furnished for what it is (designer, 2026-12-08: "every room looks the same").
            layout.Decor = UndercityDecor.Default(At);
            layout.Puddles = UndercityDecor.Puddles(At);
        }

        private static void AddExit(List<ManorOpening> exits, List<WayOut> behind, PlannedCell cell, CellSides side, Vector2 at, (int, int) stub)
        {
            if ((cell.Exits & side) == 0) return;
            (string name, WayOut way) = ExitNames.TryGetValue(stub, out (string, WayOut) known) ? known : ($"Exit {exits.Count + 1}", WayOut.Hatch);
            exits.Add(new ManorOpening(name, at, Opening));
            behind.Add(way);
        }
    }
}
