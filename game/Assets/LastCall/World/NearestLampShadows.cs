using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LastCall.World
{
    /// <summary>
    /// Sits on the camera and lets the four closest streetlamps cast shadows. It does nothing at a quality
    /// level without lamp shadows, which is how the Web level works.
    /// </summary>
    public sealed class NearestLampShadows : MonoBehaviour
    {
        private const int ShadowLamps = 4;
        private const float SecondsBetweenUpdates = 0.25f;

        [SerializeField] private Transform _lampGroup;

        private readonly int[] _nearest = new int[ShadowLamps];
        private Light[] _lamps;
        private Vector3[] _positions;
        private float _wait;

        /// <summary>Sets the object that holds the streetlamps.</summary>
        public void Use(Transform lampGroup) => _lampGroup = lampGroup;

        private void Start()
        {
            _lamps = _lampGroup.GetComponentsInChildren<Light>();
            _positions = new Vector3[_lamps.Length];
            for (int i = 0; i < _lamps.Length; i++)
                _positions[i] = _lamps[i].transform.position;
        }

        private void LateUpdate()
        {
            _wait -= Time.unscaledDeltaTime;
            if (_wait > 0f)
                return;
            _wait = SecondsBetweenUpdates;

            int found = UniversalRenderPipeline.asset.supportsAdditionalLightShadows
                ? NearestLights.Find(transform.position, _positions, _positions.Length, _nearest)
                : 0;
            for (int i = 0; i < _lamps.Length; i++)
            {
                LightShadows wanted = IsNearest(i, found) ? LightShadows.Soft : LightShadows.None;
                if (_lamps[i].shadows != wanted)
                    _lamps[i].shadows = wanted;
            }
        }

        private bool IsNearest(int lamp, int found)
        {
            for (int i = 0; i < found; i++)
            {
                if (_nearest[i] == lamp)
                    return true;
            }
            return false;
        }
    }
}
