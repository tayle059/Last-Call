using UnityEngine;

namespace LastCall.World
{
    /// <summary>Flies the camera round a closed route at a constant speed, the same way on every run.</summary>
    public sealed class StressFlythrough : MonoBehaviour
    {
        private const float MetresPerSecond = 8f;
        private const float LookAhead = 8f;

        [SerializeField] private Vector3[] _route;

        private float _length;
        private float _travelled;

        /// <summary>Sets the corners of the route and moves to its start.</summary>
        public void Fly(Vector3[] route)
        {
            _route = route;
            MeasureRoute();
            MoveTo(0f);
        }

        private void Start() => MeasureRoute();

        private void Update()
        {
            _travelled = (_travelled + MetresPerSecond * Time.deltaTime) % _length;
            MoveTo(_travelled);
        }

        private void MoveTo(float distance)
        {
            Vector3 here = PointAt(distance);
            Vector3 there = PointAt((distance + LookAhead) % _length);
            transform.SetPositionAndRotation(here, Quaternion.LookRotation(there - here));
        }

        private Vector3 PointAt(float distance)
        {
            for (int i = 0; i < _route.Length; i++)
            {
                Vector3 from = _route[i];
                Vector3 to = _route[(i + 1) % _route.Length];
                float leg = Vector3.Distance(from, to);
                if (distance <= leg)
                    return Vector3.MoveTowards(from, to, distance);
                distance -= leg;
            }
            return _route[0];
        }

        private void MeasureRoute()
        {
            _length = 0f;
            for (int i = 0; i < _route.Length; i++)
                _length += Vector3.Distance(_route[i], _route[(i + 1) % _route.Length]);
        }
    }
}
