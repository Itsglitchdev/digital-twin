using UnityEngine;

namespace DigitalTwin.Camera
{
    // Moves the scene camera between authored poses.
    public sealed class ViewCameraController : MonoBehaviour
    {
        [SerializeField] private UnityEngine.Camera _camera;

        internal bool HasCamera => _camera != null;
        internal float FieldOfView { get => _camera.fieldOfView; set => _camera.fieldOfView = value; }

        // Checks that a pose marker is independent of the moving camera.
        public bool CanUsePose(Transform pose)
        {
            return _camera != null && pose != null && pose != _camera.transform &&
                !pose.IsChildOf(_camera.transform);
        }

        //Interpolates the camera pose and optional field of view with eased progress.
        public void Blend(Pose from, Pose to, float progress, float? targetFieldOfView = null, float fromFieldOfView = 0f)
        {
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            _camera.transform.SetPositionAndRotation(
                Vector3.Lerp(from.position, to.position, eased),
                Quaternion.Slerp(from.rotation, to.rotation, eased));
            if (targetFieldOfView.HasValue)
                FieldOfView = Mathf.Lerp(fromFieldOfView, targetFieldOfView.Value, eased);
        }

        // Sets the camera to the exact pose.
        public void Snap(Pose pose)
        {
            _camera.transform.SetPositionAndRotation(pose.position, pose.rotation);
        }
    }
}
