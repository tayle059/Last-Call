using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastCall.Core.Map;
using LastCall.World;
using LastCall.World.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LastCall.Tests.EditMode
{
    /// <summary>The text map becomes solid, correctly placed geometry without touching the project's files.</summary>
    public sealed class StreetBuilderTests
    {
        private const string Map = "####\n.LS.\n====\n....\n##a#\nwwww";

        private readonly List<GameObject> _roots = new List<GameObject>();

        [TearDown]
        public void DestroyStreets()
        {
            foreach (GameObject root in _roots)
            {
                Object[] generated = MeshesIn(root).Cast<Object>().Concat(MaterialsIn(root)).ToArray();
                Object.DestroyImmediate(root);
                foreach (Object item in generated)
                    Object.DestroyImmediate(item);
            }
            _roots.Clear();
        }

        [Test]
        public void BuildsOneObjectPerLotAndLamp()
        {
            GameObject root = BuildStreet(Map);
            Assert.That(root.name, Is.EqualTo("Street"));
            Assert.That(root.transform.Find("Buildings").childCount, Is.EqualTo(3));
            Assert.That(root.transform.Find("Lamps").GetComponentsInChildren<Light>().Length, Is.EqualTo(1));
            Assert.That(root.transform.Find("PlayerStart").position, Is.EqualTo(new Vector3(8, 0, -4)));
        }

        [Test]
        public void BuildingsAreSolidAndBetween9And21Metres()
        {
            GameObject root = BuildStreet(Map);
            foreach (Transform b in root.transform.Find("Buildings"))
            {
                Assert.That(b.GetComponent<Collider>(), Is.Not.Null);
                Assert.That(b.GetComponent<Renderer>().bounds.size.y, Is.InRange(9f, 21f));
            }
        }

        [Test]
        public void SameSeedGivesSameHeights() =>
            Assert.That(Heights(1929), Is.EqualTo(Heights(1929)));

        [Test]
        public void DifferentSeedGivesDifferentHeights() =>
            Assert.That(Heights(1930), Is.Not.EqualTo(Heights(1929)));

        // The surface area only comes out right with a full roof and outer walls, no floor, and
        // nothing standing between the two cells.
        [Test]
        public void TwoCellLotIsAClosedShellFacingOutwards()
        {
            Transform lot = BuildStreet("##\nS.").transform.Find("Buildings").GetChild(0);
            Bounds bounds = lot.GetComponent<Renderer>().bounds;
            Assert.That(bounds.min, Is.EqualTo(new Vector3(-2, 0, -2)));
            Assert.That(new Vector2(bounds.size.x, bounds.size.z), Is.EqualTo(new Vector2(8, 4)));

            Mesh mesh = lot.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] corners = mesh.vertices.Select(v => lot.TransformPoint(v)).ToArray();
            Vector3[] normals = mesh.normals;
            int[] triangles = mesh.triangles;
            float area = 0f;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = corners[triangles[i]], b = corners[triangles[i + 1]], c = corners[triangles[i + 2]];
                Vector3 cross = Vector3.Cross(b - a, c - a);
                area += cross.magnitude / 2f;
                Assert.That(Vector3.Dot(cross, (a + b + c) / 3f - bounds.center), Is.GreaterThan(0f), "faces inwards");
                for (int k = 0; k < 3; k++)
                    Assert.That(Vector3.Distance(normals[triangles[i + k]], cross.normalized), Is.LessThan(0.001f));
            }
            Assert.That(area, Is.EqualTo(8 * 4 + 2 * (8 + 4) * bounds.size.y).Within(0.01f));
        }

        [Test]
        public void GroundHasOneSolidChildPerKindInTheMap()
        {
            Assert.That(GroundNames(BuildStreet(Map)), Is.EquivalentTo(new[] { "Road", "Sidewalk", "Alley", "Water" }));
            Assert.That(GroundNames(BuildStreet("S#")), Is.EqualTo(new[] { "Sidewalk" }));
        }

        [Test]
        public void KerbsAndQuaysReachDownToTheNextSurface()
        {
            Transform ground = BuildStreet("S\n=\nw").transform.Find("Ground");
            AssertSpansHeights(ground.Find("Sidewalk"), 0f, 0.15f);
            AssertSpansHeights(ground.Find("Road"), -1f, 0f);
            AssertSpansHeights(ground.Find("Water"), -1f, -1f);
        }

        [Test]
        public void BuildingStandingInWaterHasAQuayUnderIt()
        {
            Transform ground = BuildStreet("S#w").transform.Find("Ground");
            AssertSpansHeights(ground.Find("Sidewalk"), -1f, 0.15f);
        }

        [Test]
        public void BuildCreatesNoAssets()
        {
            string[] before = AssetDatabase.GetAllAssetPaths();
            GameObject root = BuildStreet(Map);
            Assert.That(AssetDatabase.GetAllAssetPaths(), Is.EquivalentTo(before));
            Assert.That(MeshesIn(root).Where(AssetDatabase.Contains), Is.Empty);
            Assert.That(MaterialsIn(root).Where(AssetDatabase.Contains), Is.Empty);
        }

        [TestCase(nameof(NoirPalette.Wall), "3A3A3C")]
        [TestCase(nameof(NoirPalette.Road), "1B1B1D")]
        [TestCase(nameof(NoirPalette.Sidewalk), "4A4A4C")]
        [TestCase(nameof(NoirPalette.Water), "0E0F11")]
        [TestCase(nameof(NoirPalette.Fog), "15161A")]
        [TestCase(nameof(NoirPalette.LampLight), "E8E2D6")]
        [TestCase(nameof(NoirPalette.Accent), "F2A33A")]
        public void PaletteColoursAreExact(string field, string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color expected);
            Assert.That((Color)typeof(NoirPalette).GetField(field).GetValue(null), Is.EqualTo(expected));
        }

        [Test]
        public void TopDownMapHasExpectedSize()
        {
            Texture2D map = RenderMap();
            Assert.That((map.width, map.height), Is.EqualTo((64, 96)));
            Object.DestroyImmediate(map);
        }

        [Test]
        public void TopDownMapPutsTheFirstRowAtTheTop()
        {
            Texture2D map = RenderMap();
            Assert.That(CellCentre(map, 0, 0), Is.EqualTo((Color32)NoirPalette.Wall));
            Assert.That(CellCentre(map, 1, 1), Is.EqualTo((Color32)NoirPalette.LampLight));
            Assert.That(CellCentre(map, 2, 1), Is.EqualTo((Color32)NoirPalette.Accent));
            Assert.That(CellCentre(map, 2, 4), Is.EqualTo((Color32)NoirPalette.Alley));
            Assert.That(CellCentre(map, 3, 5), Is.EqualTo((Color32)NoirPalette.Water));
            Object.DestroyImmediate(map);
        }

        private GameObject BuildStreet(string map, ulong seed = 1929)
        {
            GameObject root = StreetBuilder.Build(BlockPlan.Parse(map), seed);
            _roots.Add(root);
            return root;
        }

        private float[] Heights(ulong seed) =>
            BuildStreet(Map, seed).transform.Find("Buildings").Cast<Transform>()
                .Select(b => b.GetComponent<Renderer>().bounds.size.y).ToArray();

        private static string[] GroundNames(GameObject root)
        {
            Transform[] kinds = root.transform.Find("Ground").Cast<Transform>().ToArray();
            Assert.That(kinds.Select(k => k.GetComponent<MeshCollider>().sharedMesh), Has.None.Null);
            return kinds.Select(k => k.name).ToArray();
        }

        private static void AssertSpansHeights(Transform surface, float bottom, float top)
        {
            Bounds bounds = surface.GetComponent<Renderer>().bounds;
            Assert.That(bounds.min.y, Is.EqualTo(bottom).Within(0.001f), surface.name + " bottom");
            Assert.That(bounds.max.y, Is.EqualTo(top).Within(0.001f), surface.name + " top");
        }

        private static IEnumerable<Mesh> MeshesIn(GameObject root) =>
            root.GetComponentsInChildren<MeshFilter>().Select(f => f.sharedMesh).Distinct();

        private static IEnumerable<Material> MaterialsIn(GameObject root) =>
            root.GetComponentsInChildren<Renderer>().Select(r => r.sharedMaterial).Distinct();

        private static Texture2D RenderMap()
        {
            string path = Path.Combine(Application.temporaryCachePath, "map.png");
            MapRenderer.RenderTopDown(BlockPlan.Parse(Map), path);
            var texture = new Texture2D(2, 2);
            texture.LoadImage(File.ReadAllBytes(path));
            return texture;
        }

        // Texture rows count up from the bottom, map rows count down from the top.
        private static Color32 CellCentre(Texture2D map, int x, int y) =>
            map.GetPixel(x * 16 + 8, map.height - 1 - (y * 16 + 8));
    }
}
