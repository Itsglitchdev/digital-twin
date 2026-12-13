using System.Collections.Generic;
using UnityEngine;

namespace DigitalTwin.Data
{
    // Defines a factory zone, its model targets, capacity, and camera pose.
    [CreateAssetMenu(menuName = "Digital Twin/Zone Definition")]
    public sealed class ZoneDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField, Min(1)] private int _capacity = 10;
        [SerializeField] private Vector3 _cameraPosition;
        [SerializeField] private Quaternion _cameraRotation = Quaternion.identity;
        [SerializeField] private string[] _targetNames;

        public string Id => _id;
        public string DisplayName => _displayName;
        public int Capacity => _capacity;
        // The camera pose is relative to the factory root.
        public Pose CameraPose => new Pose(_cameraPosition, _cameraRotation);
        public IReadOnlyList<string> TargetNames => _targetNames;
    }
}
