using System.Collections.Generic;
using System.IO;
using LastCall.Core;
using LastCall.Core.Map;
using LastCall.Diagnostics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastCall.World.Editor
{
    /// <summary>
    /// Gives a grey-box street its look, with wet ground, lit windows, fog, moonlight and rain, and adds the
    /// moving load and the probe that measures it.
    /// </summary>
    internal static class NoirDressing
    {
        private const string VolumePath = "Assets/Settings/NoirVolume.asset";
        private const string RainMaterialPath = "Assets/LastCall/Content/Generated/Rain.mat";
        private const float FlyingHeight = 2f;

        private const int RainDrops = 6000;
        private const float RainSpeed = 13f;
        private const float RainCloudHeight = 12f;

        // Round the two big blocks in the middle, with buildings on both sides all the way: 392 m in 49 s.
        private static readonly (GridPoint, GridPoint)[] FlightCorners =
        {
            (new GridPoint(23, 35), new GridPoint(23, 36)), (new GridPoint(23, 11), new GridPoint(23, 12)),
            (new GridPoint(48, 11), new GridPoint(48, 12)), (new GridPoint(48, 35), new GridPoint(48, 36))
        };

        /// <summary>Wets the ground and puts windows in the walls. Comes before the street's assets are saved.</summary>
        public static void DressStreet(GameObject street, BlockPlan plan, ulong seed)
        {
            WetGround.SaveTextures();
            Transform ground = street.transform.Find("Ground");
            Soak(ground, CellKind.Road, 0.93f, 0.35f);
            Soak(ground, CellKind.Sidewalk, 0.75f, 0.2f);
            Soak(ground, CellKind.Alley, 0.8f, 0.35f);
            Soak(ground, CellKind.Water, 0.95f, 1f);
            AddWindows(street.transform, plan, new SeededRandom(seed).Fork("windows"));
        }

        /// <summary>Adds everything round the street: camera, weather, light, and the measured load.</summary>
        public static void AddAtmosphere(GameObject street, ulong seed)
        {
            Camera camera = AddCamera(street.transform.Find("Lamps"));
            AddMoonlight();
            AddFog();
            AddVolume();
            AddRain(camera.transform);
            new GameObject("Stress").AddComponent<StressScene>().Use(street.transform, seed);
            new GameObject("Perf Probe").AddComponent<PerfProbe>();
        }

        private static void Soak(Transform ground, CellKind kind, float smoothness, float grain) =>
            WetGround.Soak(ground.Find(kind.ToString()).GetComponent<Renderer>().sharedMaterial, smoothness, grain);

        // Most windows are dark. A few have a lamp behind a blind, and fewer still glow in the accent colour.
        private static void AddWindows(Transform street, BlockPlan plan, SeededRandom random)
        {
            var dark = new List<(Vector3, Vector3, Vector3)>();
            var pale = new List<(Vector3, Vector3, Vector3)>();
            var warm = new List<(Vector3, Vector3, Vector3)>();
            Transform buildings = street.Find("Buildings");
            foreach (BuildingLot lot in plan.Lots)
            {
                float roof = buildings.GetChild(lot.Id).GetComponent<Renderer>().bounds.max.y;
                foreach (GridPoint cell in lot.Cells)
                {
                    foreach (GridPoint side in StreetMeshes.Sides)
                    {
                        if (!FacesOpenGround(plan, cell, side))
                            continue;
                        for (float sill = 3.9f; sill + 2.2f < roof; sill += 3.3f)
                        {
                            foreach (float along in new[] { -1f, 1f })
                            {
                                float luck = random.NextFloat();
                                var panes = luck < 0.012f ? warm : luck < 0.06f ? pale : dark;
                                panes.Add(Window(cell, side, along, sill));
                            }
                        }
                    }
                }
            }

            Transform group = StreetBuilder.AddChild("Windows", street, Vector3.zero).transform;
            AddPanes(group, "Dark Windows", dark, StreetBuilder.NewMaterial("Dark Window", NoirPalette.Water, 0.9f));
            AddPanes(group, "Pale Windows", pale,
                StreetBuilder.NewGlowingMaterial("Pale Window", NoirPalette.LampLight, 0.35f));
            AddPanes(group, "Warm Windows", warm,
                StreetBuilder.NewGlowingMaterial("Warm Window", NoirPalette.Accent, 1.6f));
        }

        private static bool FacesOpenGround(BlockPlan plan, GridPoint cell, GridPoint side)
        {
            int x = cell.X + side.X, y = cell.Y + side.Y;
            return x >= 0 && x < plan.Width && y >= 0 && y < plan.Height && plan.At(x, y) != CellKind.Building;
        }

        private static (Vector3, Vector3, Vector3) Window(GridPoint cell, GridPoint side, float along, float sill)
        {
            const float width = 1.1f, height = 1.8f, proud = 0.03f;
            var outward = new Vector3(side.X, 0f, -side.Y);
            Vector3 right = Vector3.Cross(outward, Vector3.up);
            Vector3 middle = StreetBuilder.ToWorld(cell) + outward * (BlockPlan.CellSize / 2f + proud) + right * along;
            return (middle - right * (width / 2f) + Vector3.up * sill, right * width, Vector3.up * height);
        }

        private static void AddPanes(
            Transform parent, string name, List<(Vector3, Vector3, Vector3)> panes, Material material)
        {
            StreetBuilder.AddVisible(name, parent, Vector3.zero, StreetMeshes.Panes(name, panes), material)
                .isStatic = true;
        }

        private static Camera AddCamera(Transform lamps)
        {
            var eye = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = eye.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = NoirPalette.Fog;
            camera.fieldOfView = 55f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 300f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            eye.AddComponent<AudioListener>();
            eye.AddComponent<StressFlythrough>().Fly(FlightRoute());
            eye.AddComponent<NearestLampShadows>().Use(lamps);
            eye.AddComponent<LightBudget>();
            return camera;
        }

        private static Vector3[] FlightRoute()
        {
            var route = new Vector3[FlightCorners.Length];
            for (int i = 0; i < route.Length; i++)
            {
                (GridPoint a, GridPoint b) = FlightCorners[i];
                route[i] = (StreetBuilder.ToWorld(a) + StreetBuilder.ToWorld(b)) / 2f + Vector3.up * FlyingHeight;
            }
            return route;
        }

        private static void AddMoonlight()
        {
            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.transform.rotation = Quaternion.Euler(48f, 35f, 0f);
            moon.type = LightType.Directional;
            moon.color = NoirPalette.Moonlight;
            moon.intensity = 0.6f;
            moon.shadows = LightShadows.Soft;

            RenderSettings.sun = moon;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = NoirPalette.Moonlight * 0.34f;
            RenderSettings.ambientEquatorColor = NoirPalette.Moonlight * 0.28f;
            RenderSettings.ambientGroundColor = NoirPalette.Moonlight * 0.14f;
            // There is no sky picture, so the ground mirrors only what is really there.
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        }

        private static void AddFog()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = NoirPalette.Fog;
            RenderSettings.fogDensity = 0.011f;
        }

        private static void AddVolume()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile == null)
                throw new FileNotFoundException("The noir look's settings are missing.", VolumePath);
            var volume = new GameObject("Noir Volume").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        // Each drop falls from the cloud past the ground in one lifetime, so the number in the air is steady.
        private static void AddRain(Transform camera)
        {
            const float lifetime = (RainCloudHeight + FlyingHeight + 1f) / RainSpeed;
            var rain = new GameObject("Rain").AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = rain.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 5f;
            main.startLifetime = lifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(RainSpeed * 0.9f, RainSpeed * 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.022f);
            main.startColor = NoirPalette.LampLight;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = RainDrops;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            ParticleSystem.EmissionModule emission = rain.emission;
            emission.rateOverTime = RainDrops / lifetime * 1.02f; // A little over, so the cap holds it at 6,000.

            // A box points the way its Z axis does: down, and a little on the wind.
            rain.transform.rotation = Quaternion.Euler(84f, 60f, 0f);
            ParticleSystem.ShapeModule shape = rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, 34f, 0.1f);

            var streaks = rain.GetComponent<ParticleSystemRenderer>();
            streaks.renderMode = ParticleSystemRenderMode.Stretch;
            streaks.velocityScale = 0.045f;
            streaks.lengthScale = 0f;
            streaks.shadowCastingMode = ShadowCastingMode.Off;
            streaks.receiveShadows = false;
            streaks.lightProbeUsage = LightProbeUsage.Off;
            streaks.sharedMaterial = RainMaterial();

            rain.gameObject.AddComponent<RainFollower>().Follow(camera, RainCloudHeight, 10f);
        }

        private static Material RainMaterial()
        {
            Shader shader = Shader.Find("Last Call/Rain");
            var material = AssetDatabase.LoadAssetAtPath<Material>(RainMaterialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, RainMaterialPath);
            }
            material.shader = shader;
            material.SetColor("_Colour", Color.white);
            material.SetFloat("_LampStrength", 0.09f);
            material.SetFloat("_NightStrength", 0.015f);
            material.SetFloat("_MostLight", 0.8f);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
