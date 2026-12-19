using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastCall.World
{
    /// <summary>
    /// Builds smooth shapes by stretching a skin over a stack of rings, for stand-ins that need a realistic
    /// number of triangles. The rings lie flat and are listed from the bottom up.
    /// </summary>
    internal sealed class LoftMesh
    {
        /// <summary>One outline of a shape. Squareness goes from 0, an oval, to nearly 1, a box.</summary>
        public readonly struct Ring
        {
            public readonly Vector3 Centre;
            public readonly float HalfWidth;
            public readonly float HalfDepth;
            public readonly float Squareness;

            public Ring(float x, float y, float z, float halfWidth, float halfDepth, float squareness = 0f)
            {
                Centre = new Vector3(x, y, z);
                HalfWidth = halfWidth;
                HalfDepth = halfDepth;
                Squareness = squareness;
            }

            public static Ring Between(Ring a, Ring b, float t)
            {
                Vector3 centre = Vector3.Lerp(a.Centre, b.Centre, t);
                return new Ring(centre.x, centre.y, centre.z, Mathf.Lerp(a.HalfWidth, b.HalfWidth, t),
                    Mathf.Lerp(a.HalfDepth, b.HalfDepth, t), Mathf.Lerp(a.Squareness, b.Squareness, t));
            }

            public Vector3 Point(float angle)
            {
                float power = 1f - Squareness;
                return Centre + new Vector3(
                    HalfWidth * Bulge(Mathf.Cos(angle), power), 0f, HalfDepth * Bulge(Mathf.Sin(angle), power));
            }

            private static float Bulge(float value, float power) =>
                Mathf.Sign(value) * Mathf.Pow(Mathf.Abs(value), power);
        }

        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<BoneWeight> _weights = new List<BoneWeight>();
        private readonly List<List<int>> _triangles = new List<List<int>> { new List<int>() };

        /// <summary>Shapes added from now on use the mesh's next material.</summary>
        public void StartNextMaterial() => _triangles.Add(new List<int>());

        /// <summary>Adds one closed shape.</summary>
        /// <param name="swatch">Where in the colour strip its colour is, from 0 to 1.</param>
        /// <param name="around">Corners per ring.</param>
        /// <param name="between">Rows of faces from each ring to the next.</param>
        /// <param name="place">Moves the finished shape, so it can lie on its side.</param>
        /// <param name="weigh">Which bones move a point, or null for something without bones.</param>
        public void Add(Ring[] rings, float swatch, int around, int between,
            Matrix4x4? place = null, Func<Vector3, BoneWeight> weigh = null)
        {
            Matrix4x4 move = place ?? Matrix4x4.identity;
            int first = _points.Count;
            int rows = (rings.Length - 1) * between + 1;
            for (int row = 0; row < rows; row++)
            {
                int below = Mathf.Min(row / between, rings.Length - 2);
                Ring ring = Ring.Between(rings[below], rings[below + 1], (row - below * between) / (float)between);
                for (int i = 0; i < around; i++)
                    AddPoint(move.MultiplyPoint3x4(ring.Point(i * 2f * Mathf.PI / around)), swatch, weigh);
            }

            for (int row = 0; row < rows - 1; row++)
            {
                for (int i = 0; i < around; i++)
                {
                    int a = first + row * around + i;
                    int b = first + row * around + (i + 1) % around;
                    AddQuad(a, a + around, b + around, b);
                }
            }
            AddLid(rings[0].Centre, move, first, around, swatch, weigh, facesUp: false);
            AddLid(rings[rings.Length - 1].Centre, move, first + (rows - 1) * around, around, swatch, weigh,
                facesUp: true);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name, subMeshCount = _triangles.Count };
            mesh.SetVertices(_points);
            mesh.SetUVs(0, _uvs);
            for (int i = 0; i < _triangles.Count; i++)
                mesh.SetTriangles(_triangles[i], i);
            if (_weights.Count > 0)
                mesh.boneWeights = _weights.ToArray();
            mesh.RecalculateNormals();
            return mesh;
        }

        private void AddLid(Vector3 centre, Matrix4x4 move, int first, int around, float swatch,
            Func<Vector3, BoneWeight> weigh, bool facesUp)
        {
            int middle = _points.Count;
            AddPoint(move.MultiplyPoint3x4(centre), swatch, weigh);
            for (int i = 0; i < around; i++)
            {
                int a = first + i;
                int b = first + (i + 1) % around;
                AddTriangle(middle, facesUp ? b : a, facesUp ? a : b);
            }
        }

        private void AddPoint(Vector3 point, float swatch, Func<Vector3, BoneWeight> weigh)
        {
            _points.Add(point);
            _uvs.Add(new Vector2(swatch, 0.5f));
            if (weigh != null)
                _weights.Add(weigh(point));
        }

        private void AddQuad(int a, int b, int c, int d)
        {
            AddTriangle(a, b, c);
            AddTriangle(a, c, d);
        }

        private void AddTriangle(int a, int b, int c) =>
            _triangles[_triangles.Count - 1].AddRange(new[] { a, b, c });
    }
}
