using System.IO;
using LastCall.Core;
using UnityEditor;
using UnityEngine;

namespace LastCall.World.Editor
{
    /// <summary>
    /// Makes rain-soaked ground: a texture of puddles between rougher patches, and the grain that breaks up
    /// reflections outside the puddles. Both repeat seamlessly and always come out the same.
    /// </summary>
    internal static class WetGround
    {
        private const string Folder = "Assets/LastCall/Content/Generated/WetGround";
        private const int Size = 512;
        private const float MetresPerRepeat = 14f;
        private const ulong Seed = 1929;

        /// <summary>Makes a ground material wet. Its smoothness is that of the puddles.</summary>
        public static void Soak(Material ground, float smoothness, float grain)
        {
            ground.SetFloat("_Smoothness", smoothness);
            ground.SetTextureScale("_BaseMap", Vector2.one / MetresPerRepeat);
            ground.SetTexture("_MetallicGlossMap", Load("Puddles"));
            ground.EnableKeyword("_METALLICSPECGLOSSMAP");
            ground.SetTexture("_BumpMap", Load("Grain"));
            ground.SetFloat("_BumpScale", grain);
            ground.EnableKeyword("_NORMALMAP");
        }

        /// <summary>Writes the two textures into the project.</summary>
        public static void SaveTextures()
        {
            Directory.CreateDirectory(Folder);
            var random = new SeededRandom(Seed);
            float[] low = Clouds(random.Fork("puddles"), 4, 5);
            float[] fine = Clouds(random.Fork("grain"), 256, 1);

            var puddles = new Color[Size * Size];
            var heights = new float[Size * Size];
            for (int i = 0; i < puddles.Length; i++)
            {
                float puddle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.46f, 0.6f, low[i]));
                puddles[i] = new Color(0f, 0f, 0f, Mathf.Lerp(0.62f + 0.16f * fine[i], 1f, puddle));
                heights[i] = fine[i] * (1f - puddle);
            }
            Save("Puddles", puddles, isNormalMap: false);
            Save("Grain", Slopes(heights), isNormalMap: true);
        }

        private static Texture2D Load(string name) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/" + name + ".png");

        private static void Save(string name, Color[] pixels, bool isNormalMap)
        {
            string path = Folder + "/" + name + ".png";
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false, true);
            texture.SetPixels(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = isNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 8;
            importer.SaveAndReimport();
        }

        // Layers of smooth noise, each twice as fine and half as strong, from about 0 to 1.
        private static float[] Clouds(SeededRandom random, int cells, int layers)
        {
            var sum = new float[Size * Size];
            float strength = 0.5f;
            for (int layer = 0; layer < layers; layer++, cells *= 2, strength /= 2f)
            {
                var corners = new float[cells * cells];
                for (int i = 0; i < corners.Length; i++)
                    corners[i] = random.NextFloat();
                for (int y = 0; y < Size; y++)
                {
                    for (int x = 0; x < Size; x++)
                        sum[y * Size + x] += strength * Smooth(corners, cells, x * cells / (float)Size, y * cells / (float)Size);
                }
            }
            return sum;
        }

        private static float Smooth(float[] corners, int cells, float x, float y)
        {
            int left = (int)x, bottom = (int)y;
            float across = Mathf.SmoothStep(0f, 1f, x - left), up = Mathf.SmoothStep(0f, 1f, y - bottom);
            int right = (left + 1) % cells, top = (bottom + 1) % cells;
            return Mathf.Lerp(
                Mathf.Lerp(corners[bottom * cells + left], corners[bottom * cells + right], across),
                Mathf.Lerp(corners[top * cells + left], corners[top * cells + right], across), up);
        }

        private static Color[] Slopes(float[] heights)
        {
            var normals = new Color[heights.Length];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float At(int dx, int dy) => heights[(y + dy + Size) % Size * Size + (x + dx + Size) % Size];
                    Vector3 normal = new Vector3(At(-1, 0) - At(1, 0), At(0, -1) - At(0, 1), 0.5f).normalized;
                    normals[y * Size + x] = new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, normal.z * 0.5f + 0.5f);
                }
            }
            return normals;
        }
    }
}
