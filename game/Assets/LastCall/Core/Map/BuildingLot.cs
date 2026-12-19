using System.Collections.Generic;

namespace LastCall.Core.Map
{
    /// <summary>
    /// Building cells that touch edge to edge. Ids start at 0 and match the lot's position in
    /// <see cref="BlockPlan.Lots"/>: lots are numbered top to bottom, then left to right, by their first cell.
    /// </summary>
    public sealed class BuildingLot
    {
        public int Id { get; }

        /// <summary>The lot's cells in reading order (top to bottom, then left to right).</summary>
        public IReadOnlyList<GridPoint> Cells { get; }

        public BuildingLot(int id, IReadOnlyList<GridPoint> cells)
        {
            Id = id;
            Cells = cells;
        }
    }
}
