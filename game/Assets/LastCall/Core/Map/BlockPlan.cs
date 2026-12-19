using System;
using System.Collections.Generic;

namespace LastCall.Core.Map
{
    /// <summary>
    /// The neighbourhood as a grid of 4 x 4 metre cells, read from a text map:
    /// <c>=</c> road, <c>.</c> sidewalk, <c>L</c> sidewalk with a streetlamp, <c>S</c> sidewalk with the player start,
    /// <c>a</c> alley, <c>#</c> building, <c>w</c> water.
    /// </summary>
    public sealed class BlockPlan
    {
        public const float CellSize = 4f;

        private readonly CellKind[,] _cells;

        public int Width { get; }
        public int Height { get; }
        public GridPoint Start { get; }
        public IReadOnlyList<GridPoint> Lamps { get; }
        public IReadOnlyList<BuildingLot> Lots { get; }

        private BlockPlan(CellKind[,] cells, GridPoint start, List<GridPoint> lamps, List<BuildingLot> lots)
        {
            _cells = cells;
            Width = cells.GetLength(0);
            Height = cells.GetLength(1);
            Start = start;
            Lamps = lamps;
            Lots = lots;
        }

        /// <summary>What the cell at x (east) and y (south) is. Throws if it is outside the map.</summary>
        public CellKind At(int x, int y)
        {
            if (x < 0 || x >= Width)
                throw new ArgumentOutOfRangeException(nameof(x), x, "x must be from 0 to " + (Width - 1));
            if (y < 0 || y >= Height)
                throw new ArgumentOutOfRangeException(nameof(y), y, "y must be from 0 to " + (Height - 1));
            return _cells[x, y];
        }

        /// <summary>Reads a map. Throws <see cref="BlockPlanException"/> naming the first problem it finds.</summary>
        public static BlockPlan Parse(string text)
        {
            if (text == null)
                throw new ArgumentNullException(nameof(text));

            string[] rows = SplitRows(text);
            CheckNotEmpty(rows);
            CheckRowWidths(rows);
            CheckCharacters(rows);
            GridPoint start = FindStart(rows);
            CellKind[,] cells = ReadCells(rows);
            CheckRoadIsOnePiece(cells);
            List<BuildingLot> lots = FindLots(cells);
            CheckLotsCanBeReached(cells, lots);
            return new BlockPlan(cells, start, FindLamps(rows), lots);
        }

        // Both Windows and Unix line endings are fine, and so are trailing newlines.
        // Nothing else is trimmed: a stray space is an unknown character.
        private static string[] SplitRows(string text)
        {
            string unix = text.Replace("\r\n", "\n").TrimEnd('\n');
            return unix.Length == 0 ? Array.Empty<string>() : unix.Split('\n');
        }

        private static void CheckNotEmpty(string[] rows)
        {
            if (rows.Length == 0)
                throw new BlockPlanException("map is empty", 0, 0);
        }

        private static void CheckRowWidths(string[] rows)
        {
            int expected = rows[0].Length;
            for (int y = 1; y < rows.Length; y++)
            {
                if (rows[y].Length != expected)
                    throw new BlockPlanException(
                        "row " + (y + 1) + " is " + rows[y].Length + " wide, expected " + expected, y + 1, 0);
            }
        }

        private static void CheckCharacters(string[] rows)
        {
            for (int y = 0; y < rows.Length; y++)
            {
                for (int x = 0; x < rows[y].Length; x++)
                {
                    if (!TryKindOf(rows[y][x], out _))
                        throw new BlockPlanException("unknown map character '" + rows[y][x] + "'", y + 1, x + 1);
                }
            }
        }

        private static GridPoint FindStart(string[] rows)
        {
            GridPoint? start = null;
            for (int y = 0; y < rows.Length; y++)
            {
                for (int x = 0; x < rows[y].Length; x++)
                {
                    if (rows[y][x] != 'S')
                        continue;
                    if (start.HasValue)
                        throw new BlockPlanException("second player start (S)", y + 1, x + 1);
                    start = new GridPoint(x, y);
                }
            }
            if (!start.HasValue)
                throw new BlockPlanException("no player start (S)", 0, 0);
            return start.Value;
        }

        private static CellKind[,] ReadCells(string[] rows)
        {
            var cells = new CellKind[rows[0].Length, rows.Length];
            for (int y = 0; y < rows.Length; y++)
            {
                for (int x = 0; x < rows[y].Length; x++)
                {
                    TryKindOf(rows[y][x], out CellKind kind);
                    cells[x, y] = kind;
                }
            }
            return cells;
        }

        private static List<GridPoint> FindLamps(string[] rows)
        {
            var lamps = new List<GridPoint>();
            for (int y = 0; y < rows.Length; y++)
            {
                for (int x = 0; x < rows[y].Length; x++)
                {
                    if (rows[y][x] == 'L')
                        lamps.Add(new GridPoint(x, y));
                }
            }
            return lamps;
        }

        // A road with no pieces is fine, but several pieces would strand cars.
        private static void CheckRoadIsOnePiece(CellKind[,] cells)
        {
            var seen = new bool[cells.GetLength(0), cells.GetLength(1)];
            int parts = 0;
            for (int y = 0; y < cells.GetLength(1); y++)
            {
                for (int x = 0; x < cells.GetLength(0); x++)
                {
                    if (cells[x, y] != CellKind.Road || seen[x, y])
                        continue;
                    FillRegion(cells, seen, x, y);
                    parts++;
                }
            }
            if (parts > 1)
                throw new BlockPlanException("road is split into " + parts + " parts", 0, 0);
        }

        // Scanning in reading order finds each lot at its first cell, which is what numbers the lots.
        private static List<BuildingLot> FindLots(CellKind[,] cells)
        {
            var seen = new bool[cells.GetLength(0), cells.GetLength(1)];
            var lots = new List<BuildingLot>();
            for (int y = 0; y < cells.GetLength(1); y++)
            {
                for (int x = 0; x < cells.GetLength(0); x++)
                {
                    if (cells[x, y] != CellKind.Building || seen[x, y])
                        continue;
                    List<GridPoint> region = FillRegion(cells, seen, x, y);
                    region.Sort(ReadingOrder);
                    lots.Add(new BuildingLot(lots.Count, region));
                }
            }
            return lots;
        }

        private static void CheckLotsCanBeReached(CellKind[,] cells, List<BuildingLot> lots)
        {
            foreach (BuildingLot lot in lots)
            {
                if (!TouchesWalkableCell(cells, lot))
                {
                    GridPoint first = lot.Cells[0];
                    throw new BlockPlanException("building can't be reached on foot", first.Y + 1, first.X + 1);
                }
            }
        }

        private static bool TouchesWalkableCell(CellKind[,] cells, BuildingLot lot)
        {
            foreach (GridPoint cell in lot.Cells)
            {
                foreach (GridPoint next in Neighbours(cell, cells))
                {
                    CellKind kind = cells[next.X, next.Y];
                    if (kind == CellKind.Sidewalk || kind == CellKind.Alley)
                        return true;
                }
            }
            return false;
        }

        // Every cell edge-connected to (x, y) that is the same kind, marking them seen.
        private static List<GridPoint> FillRegion(CellKind[,] cells, bool[,] seen, int x, int y)
        {
            CellKind kind = cells[x, y];
            var region = new List<GridPoint>();
            var pending = new Stack<GridPoint>();
            seen[x, y] = true;
            pending.Push(new GridPoint(x, y));
            while (pending.Count > 0)
            {
                GridPoint cell = pending.Pop();
                region.Add(cell);
                foreach (GridPoint next in Neighbours(cell, cells))
                {
                    if (cells[next.X, next.Y] != kind || seen[next.X, next.Y])
                        continue;
                    seen[next.X, next.Y] = true;
                    pending.Push(next);
                }
            }
            return region;
        }

        private static IEnumerable<GridPoint> Neighbours(GridPoint cell, CellKind[,] cells)
        {
            if (cell.X > 0) yield return new GridPoint(cell.X - 1, cell.Y);
            if (cell.X < cells.GetLength(0) - 1) yield return new GridPoint(cell.X + 1, cell.Y);
            if (cell.Y > 0) yield return new GridPoint(cell.X, cell.Y - 1);
            if (cell.Y < cells.GetLength(1) - 1) yield return new GridPoint(cell.X, cell.Y + 1);
        }

        private static int ReadingOrder(GridPoint a, GridPoint b)
        {
            return a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X);
        }

        private static bool TryKindOf(char c, out CellKind kind)
        {
            switch (c)
            {
                case '=': kind = CellKind.Road; return true;
                case '.':
                case 'L':
                case 'S': kind = CellKind.Sidewalk; return true;
                case 'a': kind = CellKind.Alley; return true;
                case '#': kind = CellKind.Building; return true;
                case 'w': kind = CellKind.Water; return true;
                default: kind = CellKind.Road; return false;
            }
        }
    }
}
