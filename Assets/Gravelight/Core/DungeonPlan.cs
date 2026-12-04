using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>The sides of a grid cell. North is +z, east is +x.</summary>
    [Flags]
    public enum CellSides { None = 0, North = 1, East = 2, South = 4, West = 8 }

    /// <summary>What a grid cell holds.</summary>
    public enum CellKind { Empty, Room, Hall, Start, ExitStub }

    /// <summary>A modular piece shape: how many openings and how they are arranged.</summary>
    public enum PieceShape { Cap, Straight, Corner, Tee, Cross }

    /// <summary>One built cell of a plan: where it is, what piece fills it and how it is turned.</summary>
    public readonly struct PlannedCell
    {
        public PlannedCell(int row, int column, CellKind kind, CellSides openings, PieceShape shape, int yaw, CellSides exits)
        {
            Row = row;
            Column = column;
            Kind = kind;
            Openings = openings;
            Shape = shape;
            Yaw = yaw;
            Exits = exits;
        }

        public int Row { get; }
        public int Column { get; }
        /// <summary>Room, Hall or Start.</summary>
        public CellKind Kind { get; }
        /// <summary>Every open side: doors to neighbours and exits.</summary>
        public CellSides Openings { get; }
        public PieceShape Shape { get; }
        /// <summary>Clockwise turn of the piece seen from above, degrees: 0, 90, 180 or 270.</summary>
        public int Yaw { get; }
        /// <summary>The open sides that lead to an exit stub, not to another cell.</summary>
        public CellSides Exits { get; }
    }

    /// <summary>
    /// A map built from square modular pieces (the undercity): a text grid says where rooms and
    /// tunnels are, neighbouring cells are joined, and each cell gets the piece shape and turn that
    /// has openings on exactly its joined sides. Pure C#.
    /// <example><code>
    /// // R room, H hall, S start room, X exit (a way out beside a room), . solid rock.
    /// var plan = new DungeonPlan(new[] { "RHR", ".H.", ".S." });
    /// foreach (PlannedCell cell in plan.Cells) Place(cell.Shape, cell.Yaw, cell.Row, cell.Column);
    /// </code></example>
    /// </summary>
    public sealed class DungeonPlan
    {
        private readonly CellKind[,] _grid;
        private readonly List<PlannedCell> _cells = new List<PlannedCell>();

        /// <summary>Parses <paramref name="rows"/> (first row is the north edge).</summary>
        public DungeonPlan(IReadOnlyList<string> rows)
        {
            if (rows == null || rows.Count == 0) throw new ArgumentException("A plan needs at least one row.", nameof(rows));
            Rows = rows.Count;
            foreach (string row in rows) Columns = Math.Max(Columns, row?.Length ?? 0);
            _grid = new CellKind[Rows, Columns];
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Columns; c++)
                    _grid[r, c] = c < (rows[r]?.Length ?? 0) ? Parse(rows[r][c]) : CellKind.Empty;

            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Columns; c++)
                {
                    CellKind kind = _grid[r, c];
                    if (!IsBuilt(kind)) continue;
                    CellSides open = CellSides.None, exits = CellSides.None;
                    Join(r - 1, c, CellSides.North, kind, ref open, ref exits);
                    Join(r, c + 1, CellSides.East, kind, ref open, ref exits);
                    Join(r + 1, c, CellSides.South, kind, ref open, ref exits);
                    Join(r, c - 1, CellSides.West, kind, ref open, ref exits);
                    if (open == CellSides.None) throw new ArgumentException($"The cell at row {r}, column {c} joins nothing.", nameof(rows));
                    PieceShape shape = ShapeOf(open);
                    _cells.Add(new PlannedCell(r, c, kind, open, shape, YawFor(kind == CellKind.Hall, shape, open), exits));
                    if (kind == CellKind.Start) Start = (r, c);
                }
        }

        public int Rows { get; }
        public int Columns { get; }
        /// <summary>Every room, hall and start cell, row by row.</summary>
        public IReadOnlyList<PlannedCell> Cells => _cells;
        /// <summary>The start room's row and column, or null when the plan has none.</summary>
        public (int row, int column)? Start { get; }

        /// <summary>What is at a cell (Empty outside the grid).</summary>
        public CellKind At(int row, int column) =>
            row < 0 || column < 0 || row >= Rows || column >= Columns ? CellKind.Empty : _grid[row, column];

        private void Join(int row, int column, CellSides side, CellKind from, ref CellSides open, ref CellSides exits)
        {
            CellKind other = At(row, column);
            if (IsBuilt(other)) open |= side;
            else if (other == CellKind.ExitStub && from != CellKind.Hall)
            {
                open |= side;
                exits |= side;
            }
        }

        private static bool IsBuilt(CellKind kind) => kind == CellKind.Room || kind == CellKind.Hall || kind == CellKind.Start;

        private static CellKind Parse(char ch)
        {
            switch (char.ToUpperInvariant(ch))
            {
                case 'R': return CellKind.Room;
                case 'H': return CellKind.Hall;
                case 'S': return CellKind.Start;
                case 'X': return CellKind.ExitStub;
                default: return CellKind.Empty;
            }
        }

        /// <summary>The piece shape with openings on exactly <paramref name="open"/> sides.</summary>
        public static PieceShape ShapeOf(CellSides open)
        {
            int count = Count(open);
            if (count >= 4) return PieceShape.Cross;
            if (count == 3) return PieceShape.Tee;
            if (count == 1) return PieceShape.Cap;
            bool opposite = open == (CellSides.North | CellSides.South) || open == (CellSides.East | CellSides.West);
            return opposite ? PieceShape.Straight : PieceShape.Corner;
        }

        /// <summary>
        /// The openings of a kit piece before turning (the "Modular Dungeon" kit's conventions,
        /// measured from the pieces themselves). Halls and rooms differ for corners and straights.
        /// </summary>
        public static CellSides BaseOpenings(bool hall, PieceShape shape)
        {
            switch (shape)
            {
                case PieceShape.Cross: return CellSides.North | CellSides.East | CellSides.South | CellSides.West;
                case PieceShape.Tee: return CellSides.North | CellSides.East | CellSides.South;
                case PieceShape.Corner: return hall ? CellSides.North | CellSides.West : CellSides.North | CellSides.East;
                case PieceShape.Straight: return hall ? CellSides.North | CellSides.South : CellSides.East | CellSides.West;
                default: return CellSides.South;
            }
        }

        /// <summary>Turns a set of sides clockwise by <paramref name="degrees"/> (a multiple of 90).</summary>
        public static CellSides Rotate(CellSides sides, int degrees)
        {
            int steps = ((degrees / 90) % 4 + 4) % 4;
            int bits = (int)sides;
            for (int i = 0; i < steps; i++) bits = ((bits << 1) & 0xF) | (bits >> 3);
            return (CellSides)bits;
        }

        /// <summary>The clockwise turn that puts a piece's openings on <paramref name="open"/>.</summary>
        public static int YawFor(bool hall, PieceShape shape, CellSides open)
        {
            CellSides basic = BaseOpenings(hall, shape);
            for (int yaw = 0; yaw < 360; yaw += 90)
                if (Rotate(basic, yaw) == open) return yaw;
            throw new ArgumentException($"No turn of a {shape} piece opens {open}.");
        }

        private static int Count(CellSides sides)
        {
            int n = 0;
            for (int bits = (int)sides; bits != 0; bits >>= 1) n += bits & 1;
            return n;
        }
    }
}
