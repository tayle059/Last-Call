using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LastCall.World
{
    /// <summary>
    /// Sits on the camera and keeps the lamps and headlights in view within what the graphics API can draw.
    /// In a browser URP draws at most 32 lights per view, moonlight included, with WebGPU and WebGL 2 alike,
    /// and doesn't say which ones it drops. This switches off the farthest ones first instead.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class LightBudget : MonoBehaviour
    {
        /// <summary>URP's limit in a browser. The Web quality level keeps to it in the Editor too.</summary>
        public const int BrowserLightsPerView = 32;

        private readonly Plane[] _view = new Plane[6];
        private Camera _camera;
        private Light[] _lights;
        private bool[] _wanted;
        private Vector3[] _inViewPositions;
        private int[] _inView;
        private int[] _nearest;
        private int _qualityLevel = -1;

        // After everything has moved, so a light that comes into view is lit in the same frame.
        private void LateUpdate()
        {
            // On the first frame rather than in Start, because the cars are made in another Start.
            if (_lights == null)
                Watch(FindObjectsByType<Light>());
            KeepWithinLimit();
        }

        /// <summary>Chooses the lights to look after. Moonlight is left alone.</summary>
        public void Watch(Light[] lights)
        {
            _camera = GetComponent<Camera>();
            _lights = System.Array.FindAll(lights, light => light.type != LightType.Directional);
            _wanted = new bool[_lights.Length];
            _inViewPositions = new Vector3[_lights.Length];
            _inView = new int[_lights.Length];
        }

        /// <summary>Switches lights on and off to suit the view and the current quality level.</summary>
        public void KeepWithinLimit()
        {
            if (_qualityLevel != QualitySettings.GetQualityLevel())
                ReadLimit();
            if (_nearest.Length < _lights.Length)
                KeepNearestInView();
        }

        private void ReadLimit()
        {
            _qualityLevel = QualitySettings.GetQualityLevel();
            int perView = UniversalRenderPipeline.maxVisibleAdditionalLights;
            if (QualitySettings.names[_qualityLevel] == QualityLevels.Web)
                perView = Mathf.Min(perView, BrowserLightsPerView);
            _nearest = new int[perView - 1]; // One is the moon's.
            foreach (Light light in _lights)
                light.enabled = true;
        }

        private void KeepNearestInView()
        {
            GeometryUtility.CalculateFrustumPlanes(_camera, _view);
            int count = 0;
            for (int i = 0; i < _lights.Length; i++)
            {
                _wanted[i] = false;
                Vector3 position = _lights[i].transform.position;
                if (!CanBeSeen(position, _lights[i].range))
                    continue;
                _inView[count] = i;
                _inViewPositions[count] = position;
                count++;
            }

            int found = NearestLights.Find(transform.position, _inViewPositions, count, _nearest);
            for (int i = 0; i < found; i++)
                _wanted[_inView[_nearest[i]]] = true;
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i].enabled != _wanted[i])
                    _lights[i].enabled = _wanted[i];
            }
        }

        private bool CanBeSeen(Vector3 position, float range)
        {
            foreach (Plane side in _view)
            {
                if (side.GetDistanceToPoint(position) < -range)
                    return false;
            }
            return true;
        }
    }
}
