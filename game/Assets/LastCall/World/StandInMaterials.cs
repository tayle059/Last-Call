using System;
using UnityEngine;

namespace LastCall.World
{
    /// <summary>Materials made at runtime for the stress scene's stand-ins.</summary>
    internal static class StandInMaterials
    {
        /// <summary>A material whose colours are read from a strip, so one object needs one draw call.</summary>
        public static Material Strip(string name, float smoothness, params Color[] colours)
        {
            var strip = new Texture2D(colours.Length, 1, TextureFormat.RGBA32, false)
            {
                name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            strip.SetPixels(colours);
            strip.Apply(false, true);
            Material material = New(name, smoothness);
            material.SetTexture("_BaseMap", strip);
            return material;
        }

        /// <summary>Black, and shining in this colour.</summary>
        public static Material Glowing(string name, Color colour, float strength)
        {
            Material material = New(name, 0.5f);
            material.SetColor("_BaseColor", Color.black);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", colour.linear * strength);
            return material;
        }

        /// <summary>Where the middle of a colour is along a strip of so many.</summary>
        public static float Swatch(int index, int count) => (index + 0.5f) / count;

        private static Material New(string name, float smoothness)
        {
            const string shaderName = "Universal Render Pipeline/Lit";
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
                throw new InvalidOperationException("Shader not found: " + shaderName);
            var material = new Material(shader) { name = name };
            material.SetFloat("_Smoothness", smoothness);
            return material;
        }
    }
}
