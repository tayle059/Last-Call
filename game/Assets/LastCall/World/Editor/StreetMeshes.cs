using System.Collections.Generic;
using LastCall.Core.Map;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastCall.World.Editor
{
    /// <summary>
    /// Makes the street's meshes. Every face has its own corners, so edges stay hard, and UVs are in metres.
    /// </summary>
    internal static class StreetMeshes
    {
        private const float WaterHeight = -1f;

        internal static readonly GridPoint[] Sides =
        {
            new GridPoint(0, -1), new GridPoint(1, 0), new GridPoint(0, 1), new GridPoint(-1, 0)
        };

        /// <summary>
        /// The surface of every cell of one kind, with kerbs and quay walls down to lower neighbours.
        /// The sidewalk mesh also holds the quay under buildings that stand at the water.
        /// </summary>
        public static Mesh Ground(BlockPlan plan, CellKind kind)
        {
            var quads = new QuadList();
            for (int y = 0; y < plan.Height; y++)
            {
                for (int x = 0; x < plan.Width; x++)
                {
                    var cell = new GridPoint(x, y);
                    CellKind here = plan.At(x, y);
                    if (here == kind)
                        quads.AddTop(cell, HeightOf(here));
                    else if (kind != CellKind.Sidewalk || here != CellKind.Building)
                        continue;
                    AddDrops(quads, plan, cell, HeightOf(here));
                }
            }
            Mesh mesh = quads.ToMesh("Ground " + kind);
            mesh.RecalculateTangents(); // For the grain of wet ground.
            return mesh;
        }

        /// <summary>Roof and outer walls of one building, relative to the centre of the lot's first cell.</summary>
        public static Mesh Lot(BuildingLot lot, float height)
        {
            var quads = new QuadList();
            var inside = new HashSet<GridPoint>(lot.Cells);
            GridPoint first = lot.Cells[0];
            foreach (GridPoint cell in lot.Cells)
            {
                var local = new GridPoint(cell.X - first.X, cell.Y - first.Y);
                quads.AddTop(local, height);
                foreach (GridPoint side in Sides)
                {
                    if (!inside.Contains(Next(cell, side)))
                        quads.AddWall(local, side, HeightOf(CellKind.Building), height);
                }
            }
            return quads.ToMesh("Lot " + lot.Id.ToString("00"));
        }

        /// <summary>One flat rectangle for each corner, right and up, as seen by someone facing it.</summary>
        public static Mesh Panes(string name, IEnumerable<(Vector3 Corner, Vector3 Right, Vector3 Up)> panes)
        {
            var quads = new QuadList();
            foreach ((Vector3 corner, Vector3 right, Vector3 up) in panes)
                quads.Add(corner, right, up);
            return quads.ToMesh(name);
        }

        /// <summary>A closed box.</summary>
        public static Mesh Box(string name, Vector3 centre, Vector3 size)
        {
            var quads = new QuadList();
            AddFacePair(quads, centre, Vector3.right * size.x, Vector3.up * size.y, Vector3.forward * size.z);
            AddFacePair(quads, centre, Vector3.forward * size.z, Vector3.up * size.y, Vector3.left * size.x);
            AddFacePair(quads, centre, Vector3.right * size.x, Vector3.forward * size.z, Vector3.down * size.y);
            return quads.ToMesh(name);
        }

        // The two faces spanned by right and up, half of depth before and behind the centre.
        private static void AddFacePair(QuadList quads, Vector3 centre, Vector3 right, Vector3 up, Vector3 depth)
        {
            quads.Add(centre - (right + up + depth) / 2f, right, up);
            quads.Add(centre + (right - up + depth) / 2f, -right, up);
        }

        private static void AddDrops(QuadList quads, BlockPlan plan, GridPoint cell, float height)
        {
            foreach (GridPoint side in Sides)
            {
                GridPoint next = Next(cell, side);
                if (next.X < 0 || next.X >= plan.Width || next.Y < 0 || next.Y >= plan.Height)
                    continue;
                CellKind neighbour = plan.At(next.X, next.Y);
                // A building's own wall already closes the step next to it.
                if (neighbour != CellKind.Building && HeightOf(neighbour) < height)
                    quads.AddWall(cell, side, HeightOf(neighbour), height);
            }
        }

        private static GridPoint Next(GridPoint cell, GridPoint side) =>
            new GridPoint(cell.X + side.X, cell.Y + side.Y);

        private static float HeightOf(CellKind kind)
        {
            switch (kind)
            {
                case CellKind.Sidewalk:
                case CellKind.Alley: return StreetGrid.SidewalkHeight;
                case CellKind.Water: return WaterHeight;
                default: return 0f;
            }
        }

        private sealed class QuadList
        {
            private readonly List<Vector3> _corners = new List<Vector3>();
            private readonly List<Vector3> _normals = new List<Vector3>();
            private readonly List<Vector2> _uvs = new List<Vector2>();
            private readonly List<int> _triangles = new List<int>();

            public void AddTop(GridPoint cell, float height)
            {
                const float half = BlockPlan.CellSize / 2f;
                Vector3 corner = StreetBuilder.ToWorld(cell) + new Vector3(-half, height, -half);
                Add(corner, Vector3.right * BlockPlan.CellSize, Vector3.forward * BlockPlan.CellSize);
            }

            public void AddWall(GridPoint cell, GridPoint side, float bottom, float top)
            {
                var outward = new Vector3(side.X, 0f, -side.Y);
                Vector3 right = Vector3.Cross(outward, Vector3.up);
                Vector3 corner = StreetBuilder.ToWorld(cell) + (outward - right) * (BlockPlan.CellSize / 2f);
                Add(corner + Vector3.up * bottom, right * BlockPlan.CellSize, Vector3.up * (top - bottom));
            }

            /// <summary>Adds a rectangle from its lower left corner, as seen by someone facing it.</summary>
            public void Add(Vector3 corner, Vector3 right, Vector3 up)
            {
                int first = _corners.Count;
                Vector3 normal = Vector3.Cross(up, right).normalized;
                foreach (Vector3 point in new[] { corner, corner + up, corner + up + right, corner + right })
                {
                    _corners.Add(point);
                    _normals.Add(normal);
                    _uvs.Add(new Vector2(Vector3.Dot(point, right.normalized), Vector3.Dot(point, up.normalized)));
                }
                _triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                if (_corners.Count > ushort.MaxValue)
                    mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(_corners);
                mesh.SetNormals(_normals);
                mesh.SetUVs(0, _uvs);
                mesh.SetTriangles(_triangles, 0);
                return mesh;
            }
        }
    }
}
