using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastCall.Core;
using LastCall.Core.Map;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LastCall.World.Editor
{
    /// <summary>Turns a text map into a street: ground, buildings, lamps and the player's start.</summary>
    public static class StreetBuilder
    {
        private const string MapPath = "Assets/LastCall/Content/Maps/test-street.txt";
        private const string GeneratedFolder = "Assets/LastCall/Content/Generated/TestStreet";
        private const string ScenePath = "Assets/Scenes/TestStreet.unity";
        private const ulong TestSeed = 1929;

        private const float MinBuildingHeight = 9f;
        private const float MaxBuildingHeight = 21f;
        private const float LampHeight = 4.5f;
        private const float EyeHeight = 1.65f;

        /// <summary>The centre of a cell, at road level. Map north is +Z.</summary>
        public static Vector3 ToWorld(GridPoint p) =>
            new Vector3(p.X * BlockPlan.CellSize, 0f, -p.Y * BlockPlan.CellSize);

        /// <summary>
        /// Builds the street in the open scene. Its meshes and materials exist only in memory, and no
        /// files are written. The same plan and seed always give the same street.
        /// </summary>
        public static GameObject Build(BlockPlan plan, ulong seed)
        {
            if (plan == null)
                throw new ArgumentNullException(nameof(plan));

            var root = new GameObject("Street");
            AddGround(plan, AddChild("Ground", root.transform, Vector3.zero).transform);
            AddBuildings(plan, new SeededRandom(seed).Fork("heights"),
                AddChild("Buildings", root.transform, Vector3.zero).transform);
            AddLamps(plan, AddChild("Lamps", root.transform, Vector3.zero).transform);
            foreach (Transform part in root.GetComponentsInChildren<Transform>())
                part.gameObject.isStatic = true;
            AddChild("PlayerStart", root.transform, ToWorld(plan.Start));
            return root;
        }

        /// <summary>
        /// Rebuilds the test scene from the map file, saves it with its meshes and materials, and puts it
        /// first in the build. Running it again replaces what it made before.
        /// </summary>
        [MenuItem("Last Call/Build Test Street")]
        public static void BuildTestScene()
        {
            var map = AssetDatabase.LoadAssetAtPath<TextAsset>(MapPath);
            if (map == null)
                throw new FileNotFoundException("The test street's map is missing.", MapPath);
            BlockPlan plan = BlockPlan.Parse(map.text);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject street = Build(plan, TestSeed);
            SaveMeshesAndMaterials(street);
            AddCamera(plan);
            AddNightLight();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Could not save " + ScenePath);
            PutFirstInBuild(ScenePath);
            AssetDatabase.SaveAssets();
        }

        private static void AddGround(BlockPlan plan, Transform parent)
        {
            foreach (CellKind kind in KindsIn(plan))
            {
                if (kind != CellKind.Building)
                    AddSolid(kind.ToString(), parent, Vector3.zero, StreetMeshes.Ground(plan, kind), NewMaterial(kind));
            }
        }

        private static IEnumerable<CellKind> KindsIn(BlockPlan plan)
        {
            var kinds = new SortedSet<CellKind>();
            for (int y = 0; y < plan.Height; y++)
            {
                for (int x = 0; x < plan.Width; x++)
                    kinds.Add(plan.At(x, y));
            }
            return kinds;
        }

        private static void AddBuildings(BlockPlan plan, SeededRandom heights, Transform parent)
        {
            if (plan.Lots.Count == 0)
                return;
            Material material = NewMaterial(CellKind.Building);
            foreach (BuildingLot lot in plan.Lots)
            {
                float height = Mathf.Lerp(MinBuildingHeight, MaxBuildingHeight, heights.NextFloat());
                Mesh mesh = StreetMeshes.Lot(lot, height);
                AddSolid(mesh.name, parent, ToWorld(lot.Cells[0]), mesh, material);
            }
        }

        private static void AddLamps(BlockPlan plan, Transform parent)
        {
            if (plan.Lamps.Count == 0)
                return;
            Mesh post = StreetMeshes.Box(
                "Lamp Post", Vector3.up * (LampHeight / 2f), new Vector3(0.14f, LampHeight, 0.14f));
            Mesh bulb = StreetMeshes.Box("Lamp Bulb", Vector3.zero, Vector3.one * 0.32f);
            Material postMaterial = NewMaterial("Lamp Post", NoirPalette.Wall, 0.1f);
            Material bulbMaterial = NewMaterial("Lamp Bulb", Color.black, 0.1f);
            bulbMaterial.EnableKeyword("_EMISSION");
            bulbMaterial.SetColor("_EmissionColor", NoirPalette.LampLight);
            // Without this flag Unity switches the glow off again when the material is saved.
            bulbMaterial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;

            for (int i = 0; i < plan.Lamps.Count; i++)
            {
                Vector3 foot = ToWorld(plan.Lamps[i]) + Vector3.up * StreetMeshes.SidewalkHeight;
                Transform lamp = AddVisible("Lamp " + i.ToString("00"), parent, foot, post, postMaterial).transform;
                AddVisible("Bulb", lamp, Vector3.up * LampHeight, bulb, bulbMaterial);
                AddSpotLight(lamp);
            }
        }

        private static void AddSpotLight(Transform lamp)
        {
            // Just under the bulb.
            GameObject spot = AddChild("Light", lamp, Vector3.up * (LampHeight - 0.2f));
            spot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var light = spot.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = NoirPalette.LampLight;
            light.range = 12f;
            light.spotAngle = 140f;
            light.innerSpotAngle = 70f;
            light.intensity = 100f;
            light.shadows = LightShadows.None;
        }

        private static GameObject AddChild(string name, Transform parent, Vector3 localPosition)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = localPosition;
            return child;
        }

        private static GameObject AddVisible(
            string name, Transform parent, Vector3 localPosition, Mesh mesh, Material material)
        {
            GameObject child = AddChild(name, parent, localPosition);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            child.AddComponent<MeshRenderer>().sharedMaterial = material;
            return child;
        }

        private static void AddSolid(
            string name, Transform parent, Vector3 localPosition, Mesh mesh, Material material)
        {
            AddVisible(name, parent, localPosition, mesh, material).AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private static Material NewMaterial(CellKind kind) =>
            NewMaterial(kind.ToString(), NoirPalette.Of(kind), kind == CellKind.Water ? 0.8f : 0.1f);

        private static Material NewMaterial(string name, Color colour, float smoothness)
        {
            const string shaderName = "Universal Render Pipeline/Lit";
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
                throw new InvalidOperationException("Shader not found: " + shaderName);
            var material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Smoothness", smoothness);
            return material;
        }

        // Eye height at the player's start, looking east along the quay.
        private static void AddCamera(BlockPlan plan)
        {
            var eye = new GameObject("Main Camera") { tag = "MainCamera" };
            eye.transform.position = ToWorld(plan.Start) + Vector3.up * (StreetMeshes.SidewalkHeight + EyeHeight);
            eye.transform.rotation = Quaternion.Euler(0f, 95f, 0f);
            var camera = eye.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = NoirPalette.Fog;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 500f;
            eye.AddComponent<AudioListener>();
        }

        // Just enough light to tell walls, roofs and streets apart away from the lamps.
        private static void AddNightLight()
        {
            var night = new GameObject("Night Light");
            night.transform.rotation = Quaternion.Euler(40f, 30f, 0f);
            var light = night.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.8f;
            light.shadows = LightShadows.None;
            // No sky yet, so nothing for the water to mirror either.
            RenderSettings.skybox = null;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.gray;
        }

        private static void PutFirstInBuild(string scenePath)
        {
            var others = EditorBuildSettings.scenes.Where(s => s.path != scenePath);
            EditorBuildSettings.scenes = others.Prepend(new EditorBuildSettingsScene(scenePath, true)).ToArray();
        }

        // Updates assets that already exist, so their ids and the scene's links to them stay the same,
        // and deletes the ones this street no longer uses.
        private static void SaveMeshesAndMaterials(GameObject street)
        {
            Directory.CreateDirectory(GeneratedFolder + "/Meshes");
            Directory.CreateDirectory(GeneratedFolder + "/Materials");
            AssetDatabase.Refresh();

            var saved = new Dictionary<Object, Object>();
            foreach (MeshFilter filter in street.GetComponentsInChildren<MeshFilter>())
            {
                filter.sharedMesh = SaveOnce(filter.sharedMesh, "/Meshes/", ".asset", saved);
                if (filter.TryGetComponent(out MeshCollider collider))
                    collider.sharedMesh = filter.sharedMesh;
                var renderer = filter.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = SaveOnce(renderer.sharedMaterial, "/Materials/", ".mat", saved);
            }

            var current = new HashSet<string>(saved.Values.Select(AssetDatabase.GetAssetPath));
            foreach (string path in AssetDatabase.FindAssets("", new[] { GeneratedFolder })
                         .Select(AssetDatabase.GUIDToAssetPath).Distinct().ToArray())
            {
                if (!AssetDatabase.IsValidFolder(path) && !current.Contains(path))
                    AssetDatabase.DeleteAsset(path);
            }
            foreach (Object made in saved.Keys.Where(made => !AssetDatabase.Contains(made)).ToArray())
                Object.DestroyImmediate(made);
            AssetDatabase.SaveAssets();
        }

        private static T SaveOnce<T>(T made, string subfolder, string extension, Dictionary<Object, Object> saved)
            where T : Object
        {
            if (saved.TryGetValue(made, out Object done))
                return (T)done;
            string path = GeneratedFolder + subfolder + made.name + extension;
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                AssetDatabase.CreateAsset(made, path);
                asset = made;
            }
            else
            {
                EditorUtility.CopySerialized(made, asset);
            }
            saved.Add(made, asset);
            return asset;
        }
    }
}
