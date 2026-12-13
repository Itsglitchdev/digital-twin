using System;
using DigitalTwin.Data;
using UnityEngine;

namespace DigitalTwin.Cctv
{
    // Stores the pitch and yaw of an authored CCTV pose.
    [Serializable]
    public struct ZoneCameraAngle
    {
        [SerializeField, Range(-90f, 90f)] private float _pitch;
        [SerializeField, Range(-180f, 180f)] private float _yaw;

        public Quaternion Rotation => Quaternion.Euler(_pitch, _yaw, 0f);
    }

    // Defines the identity, zone, pose, and field of view of a CCTV camera.
    [CreateAssetMenu(menuName = "Digital Twin/CCTV Point")]
    public sealed class CctvPointDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private Vector3 _worldPosition;
        [SerializeField] private ZoneCameraAngle _angle;
        [SerializeField, Range(10f, 120f)] private float _fieldOfView = 60f;
        [SerializeField] private ZoneDefinition _zone;

        public string Id => _id;
        public string DisplayName => _displayName;
        public Vector3 WorldPosition => _worldPosition;
        public float FieldOfView => _fieldOfView;
        public ZoneDefinition Zone => _zone;
        public Pose CameraPose => new Pose(_worldPosition, _angle.Rotation);
    }
}
