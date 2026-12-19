using System;
using System.IO;
using LastCall.Core.Map;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastCall.World.Editor
{
    /// <summary>Draws a map from above as a PNG, straight from its cells, without a scene or a camera.</summary>
    public static class MapRenderer
    {
        /// <summary>
        /// Writes the map to <paramref name="pngPath"/> with north at the top. Lamps are dots and the
        /// player start is a square.
        /// </summary>
        public static void RenderTopDown(BlockPlan plan, string pngPath, int pixelsPerCell = 16)
        {
            if (plan == null)
                throw new ArgumentNullException(nameof(plan));
            if (pixelsPerCell < 1)
                throw new ArgumentOutOfRangeException(nameof(pixelsPerCell), pixelsPerCell, "must be at least 1");

            var texture = new Texture2D(
                plan.Width * pixelsPerCell, plan.Height * pixelsPerCell, TextureFormat.RGB24, false);
            try
            {
                texture.SetPixels32(Draw(plan, pixelsPerCell));
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(pngPath)));
                File.WriteAllBytes(pngPath, texture.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static Color32[] Draw(BlockPlan plan, int size)
        {
            var pixels = new Color32[plan.Width * size * plan.Height * size];
            for (int y = 0; y < plan.Height; y++)
            {
                for (int x = 0; x < plan.Width; x++)
                    Fill(pixels, plan, size, new GridPoint(x, y), NoirPalette.Of(plan.At(x, y)), (dx, dy) => true);
            }

            float radius = size / 4f;
            foreach (GridPoint lamp in plan.Lamps)
                Fill(pixels, plan, size, lamp, NoirPalette.LampLight, (dx, dy) => dx * dx + dy * dy <= radius * radius);
            Fill(pixels, plan, size, plan.Start, NoirPalette.Accent,
                (dx, dy) => Mathf.Abs(dx) <= radius && Mathf.Abs(dy) <= radius);
            return pixels;
        }

        // Colours the cell's pixels that the shape covers. The shape gets offsets from the cell's centre.
        private static void Fill(
            Color32[] pixels, BlockPlan plan, int size, GridPoint cell, Color32 colour, Func<float, float, bool> covers)
        {
            for (int py = 0; py < size; py++)
            {
                // Textures start at the bottom row, maps at the top one.
                int row = plan.Height * size - 1 - (cell.Y * size + py);
                for (int px = 0; px < size; px++)
                {
                    if (covers(px + 0.5f - size / 2f, py + 0.5f - size / 2f))
                        pixels[row * plan.Width * size + cell.X * size + px] = colour;
                }
            }
        }
    }
}
