using UnityEngine;
using Ring = LastCall.World.LoftMesh.Ring;

namespace LastCall.World
{
    /// <summary>A stand-in for the game's cars: a tall 1920s saloon with two lit headlamps.</summary>
    internal sealed class StandInCar
    {
        private const float Paint = 0.125f, Tyre = 0.375f, Trim = 0.625f, Glass = 0.875f;
        private const float LampSide = 0.42f, LampHeight = 0.98f, LampFront = 1.98f;

        // Stands a stack of rings on its back end, so it is listed from the back of the car to the front.
        private static readonly Matrix4x4 LyingForward = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));

        private readonly Mesh _mesh = MakeMesh();
        private readonly Material[] _materials =
        {
            StandInMaterials.Strip("Car", 0.8f,
                NoirPalette.Road * 0.8f, NoirPalette.Water * 0.7f, NoirPalette.Sidewalk * 1.5f, NoirPalette.Water),
            StandInMaterials.Glowing("Headlamp", NoirPalette.Accent, 12f)
        };

        /// <summary>Creates one car, facing +Z with its wheels at zero. All cars share the mesh and materials.</summary>
        public GameObject Create(string name, Transform parent)
        {
            var car = new GameObject(name);
            car.transform.SetParent(parent, false);
            car.AddComponent<MeshFilter>().sharedMesh = _mesh;
            car.AddComponent<MeshRenderer>().sharedMaterials = _materials;
            AddHeadlight(car.transform, "Left Headlight", -LampSide);
            AddHeadlight(car.transform, "Right Headlight", LampSide);
            return car;
        }

        private static void AddHeadlight(Transform car, string name, float side)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(car, false);
            light.transform.localPosition = new Vector3(side, LampHeight, LampFront + 0.1f);
            light.transform.localRotation = Quaternion.Euler(7f, side * 6f, 0f);
            light.type = LightType.Spot;
            light.color = NoirPalette.Accent;
            light.range = 20f;
            light.spotAngle = 50f;
            light.innerSpotAngle = 15f;
            light.intensity = 160f;
            light.shadows = LightShadows.None;
        }

        private static Mesh MakeMesh()
        {
            var loft = new LoftMesh();
            AddBody(loft);
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float axle in new[] { -1.3f, 1.4f })
                    AddWheelAndMudguard(loft, side, axle);
                AddLamp(loft, side * LampSide, 0.13f, LampFront - 0.2f, LampFront, Trim);
            }
            loft.StartNextMaterial();
            foreach (float side in new[] { -1f, 1f })
                AddLamp(loft, side * LampSide, 0.105f, LampFront, LampFront + 0.03f, Paint);

            Mesh mesh = loft.ToMesh("Stand-in Car");
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddBody(LoftMesh loft)
        {
            // Under the body, with the running boards.
            loft.Add(new[]
            {
                new Ring(0f, 0.3f, 0f, 0.5f, 1.9f, 0.8f), new Ring(0f, 0.36f, 0f, 0.82f, 1.5f, 0.85f),
                new Ring(0f, 0.42f, 0f, 0.82f, 1.5f, 0.85f), new Ring(0f, 0.5f, 0f, 0.6f, 2f, 0.8f)
            }, Paint, 32, 1);
            // The bonnet, narrower towards the radiator.
            loft.Add(new[]
            {
                Along(0.35f, 0.5f, 1.22f, 0.6f), Along(1.2f, 0.5f, 1.2f, 0.5f), Along(1.78f, 0.5f, 1.17f, 0.4f)
            }, Paint, 28, 3, LyingForward);
            loft.Add(new[]
            {
                Along(1.78f, 0.45f, 1.2f, 0.42f), Along(1.86f, 0.45f, 1.2f, 0.42f)
            }, Trim, 28, 1, LyingForward);
            // The cabin: doors, a band of windows and an overhanging roof.
            loft.Add(new[]
            {
                new Ring(0f, 0.45f, -0.75f, 0.7f, 1.2f, 0.75f), new Ring(0f, 0.85f, -0.75f, 0.76f, 1.22f, 0.75f),
                new Ring(0f, 1.25f, -0.75f, 0.75f, 1.2f, 0.75f)
            }, Paint, 36, 4);
            loft.Add(new[]
            {
                new Ring(0f, 1.25f, -0.75f, 0.71f, 1.15f, 0.75f), new Ring(0f, 1.68f, -0.78f, 0.68f, 1.08f, 0.75f)
            }, Glass, 36, 2);
            loft.Add(new[]
            {
                new Ring(0f, 1.66f, -0.75f, 0.73f, 1.2f, 0.7f), new Ring(0f, 1.74f, -0.75f, 0.73f, 1.2f, 0.7f),
                new Ring(0f, 1.82f, -0.78f, 0.62f, 1.02f, 0.65f), new Ring(0f, 1.85f, -0.8f, 0.3f, 0.6f, 0.6f)
            }, Paint, 36, 2);
            // Bumpers.
            foreach (float end in new[] { -2.15f, 2.15f })
            {
                loft.Add(new[]
                {
                    new Ring(0f, 0.42f, end, 0.78f, 0.04f, 0.7f), new Ring(0f, 0.52f, end, 0.78f, 0.04f, 0.7f)
                }, Trim, 16, 1);
            }
        }

        private static void AddWheelAndMudguard(LoftMesh loft, float side, float axle)
        {
            Matrix4x4 onItsSide = Matrix4x4.TRS(
                new Vector3(side * 0.7f, 0.37f, axle), Quaternion.Euler(0f, 0f, 90f), Vector3.one);
            loft.Add(new[]
            {
                new Ring(0f, -0.08f, 0f, 0.3f, 0.3f), new Ring(0f, -0.06f, 0f, 0.37f, 0.37f),
                new Ring(0f, 0.06f, 0f, 0.37f, 0.37f), new Ring(0f, 0.08f, 0f, 0.3f, 0.3f)
            }, Tyre, 28, 2, onItsSide);
            loft.Add(new[]
            {
                new Ring(0f, -0.1f, 0f, 0.14f, 0.14f), new Ring(0f, 0.1f, 0f, 0.14f, 0.14f)
            }, Trim, 16, 1, onItsSide);
            loft.Add(new[]
            {
                new Ring(side * 0.7f, 0.62f, axle - 0.05f, 0.15f, 0.56f, 0.3f),
                new Ring(side * 0.7f, 0.74f, axle, 0.15f, 0.46f, 0.3f),
                new Ring(side * 0.69f, 0.82f, axle, 0.11f, 0.26f, 0.2f)
            }, Paint, 24, 4);
        }

        private static void AddLamp(LoftMesh loft, float side, float radius, float back, float front, float swatch)
        {
            loft.Add(new[]
            {
                new Ring(side, back, -LampHeight, radius * 0.6f, radius * 0.6f),
                new Ring(side, Mathf.Lerp(back, front, 0.6f), -LampHeight, radius, radius),
                new Ring(side, front, -LampHeight, radius, radius)
            }, swatch, 20, 2, LyingForward);
        }

        // An upright outline this far along the car, from bottom to top.
        private static Ring Along(float forward, float bottom, float top, float halfWidth) =>
            new Ring(0f, forward, -(bottom + top) / 2f, halfWidth, (top - bottom) / 2f, 0.6f);
    }
}
