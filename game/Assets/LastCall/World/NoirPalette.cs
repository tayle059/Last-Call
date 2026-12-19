using System;
using LastCall.Core.Map;
using UnityEngine;

namespace LastCall.World
{
    /// <summary>The colours of the city at night, as sRGB values.</summary>
    public static class NoirPalette
    {
        public static readonly Color Wall = new Color32(0x3A, 0x3A, 0x3C, 0xFF);
        public static readonly Color Road = new Color32(0x1B, 0x1B, 0x1D, 0xFF);
        public static readonly Color Sidewalk = new Color32(0x4A, 0x4A, 0x4C, 0xFF);
        public static readonly Color Alley = Color.Lerp(Road, Sidewalk, 0.5f);
        public static readonly Color Water = new Color32(0x0E, 0x0F, 0x11, 0xFF);
        public static readonly Color Fog = new Color32(0x15, 0x16, 0x1A, 0xFF);
        public static readonly Color LampLight = new Color32(0xE8, 0xE2, 0xD6, 0xFF);
        public static readonly Color Moonlight = new Color32(0xC4, 0xCA, 0xD4, 0xFF);
        public static readonly Color Accent = new Color32(0xF2, 0xA3, 0x3A, 0xFF);

        /// <summary>The colour a kind of map cell is drawn in.</summary>
        public static Color Of(CellKind kind)
        {
            switch (kind)
            {
                case CellKind.Road: return Road;
                case CellKind.Sidewalk: return Sidewalk;
                case CellKind.Alley: return Alley;
                case CellKind.Building: return Wall;
                case CellKind.Water: return Water;
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "no colour for this kind of cell");
            }
        }
    }
}
