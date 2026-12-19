using LastCall.Core.Map;
using UnityEngine;

namespace LastCall.World
{
    /// <summary>What kind of surface each 4 x 4 metre cell of a built street is, for things that move about on it.</summary>
    public sealed class StreetGrid : MonoBehaviour
    {
        public const float SidewalkHeight = 0.15f;

        [SerializeField] private int _width;
        [SerializeField] private int _height;
        [SerializeField] private byte[] _kinds;

        public int Width => _width;
        public int Height => _height;

        /// <summary>The centre of a cell, at road level. Map north is +Z.</summary>
        public static Vector3 ToWorld(GridPoint p) =>
            new Vector3(p.X * BlockPlan.CellSize, 0f, -p.Y * BlockPlan.CellSize);

        public void Store(BlockPlan plan)
        {
            _width = plan.Width;
            _height = plan.Height;
            _kinds = new byte[_width * _height];
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                    _kinds[y * _width + x] = (byte)plan.At(x, y);
            }
        }

        /// <summary>Whether a cell is of this kind. Cells outside the map are of no kind.</summary>
        public bool Is(GridPoint cell, CellKind kind) =>
            cell.X >= 0 && cell.X < _width && cell.Y >= 0 && cell.Y < _height
            && _kinds[cell.Y * _width + cell.X] == (byte)kind;
    }
}
