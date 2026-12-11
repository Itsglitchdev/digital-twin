using UnityEngine;

namespace DigitalTwin.Camera
{
    // Moves the scene camera between authored position and rotation markers
    public sealed class ViewCameraController : MonoBehaviour
    {
        [SerializeField] private UnityEngine.Camera _camera;

        internal bool HasCamera => _camera != null;

        // Checks that the marker stays independent of the moving camera
        public bool CanUsePose(Transform pose)
        {
            return _camera != null && pose != null && pose != _camera.transform &&
                !pose.IsChildOf(_camera.transform);
        }

        // Interpolates position and rotation using a smooth start and finish
        public void Blend(Transform from, Transform to, float progress)
        {
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            _camera.transform.SetPositionAndRotation(
                Vector3.Lerp(from.position, to.position, eased),
                Quaternion.Slerp(from.rotation, to.rotation, eased));
        }

        // Places the camera exactly at the given marker
        public void Snap(Transform pose)
        {
            _camera.transform.SetPositionAndRotation(pose.position, pose.rotation);
        }
    }
}
