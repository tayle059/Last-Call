using UnityEngine;

namespace LastCall.World
{
    /// <summary>
    /// Keeps the rain cloud over and slightly ahead of the camera. Drops already falling stay where they
    /// are in the world.
    /// </summary>
    public sealed class RainFollower : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private float _height;
        [SerializeField] private float _ahead;

        /// <summary>Follows this camera from so many metres above and ahead of it.</summary>
        public void Follow(Transform target, float height, float ahead)
        {
            _target = target;
            _height = height;
            _ahead = ahead;
            LateUpdate();
        }

        private void LateUpdate()
        {
            Vector3 forward = _target.forward;
            forward.y = 0f;
            transform.position = _target.position + Vector3.up * _height + forward * _ahead;
        }
    }
}
