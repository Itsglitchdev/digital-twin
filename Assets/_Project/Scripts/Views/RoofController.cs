using UnityEngine;
using UnityEngine.Playables;

namespace DigitalTwin.Views
{
    // Samples the roof Timeline and applies exact poses when it stops
    public sealed class RoofController : MonoBehaviour
    {
        [SerializeField] private PlayableDirector _director;
        [SerializeField] private Transform _roof;
        [SerializeField] private Transform _closedPose;
        [SerializeField] private Transform _raisedPose;

        internal string ConfigurationError()
        {
            if (!_director) return "Director is unassigned";
            if (!_director.playableAsset) return "Director.Playable Asset is unassigned (assign RoofLift)";
            if (!_roof) return "Roof is unassigned";
            if (!IsIndependentPose(_closedPose)) return "Closed Pose is missing or follows Roof";
            if (!IsIndependentPose(_raisedPose)) return "Raised Pose is missing or follows Roof";
            if (_director.duration <= 0 || double.IsInfinity(_director.duration))
                return "Director Timeline requires a finite positive duration";
            foreach (var output in _director.playableAsset.outputs)
                if (output.outputTargetType == typeof(Animator) &&
                    _director.GetGenericBinding(output.sourceObject) is Animator animator &&
                    animator.transform == _roof)
                    return null;
            return "Director Animation track must bind to the Roof Animator";
        }

        public bool IsConfigured => ConfigurationError() == null;

        public void BeginSampling()
        {
            _director.timeUpdateMode = DirectorUpdateMode.Manual;
            _director.extrapolationMode = DirectorWrapMode.Hold;
            _director.RebuildGraph();
        }

        public void Sample(float normalizedTime)
        {
            _director.time = Mathf.Clamp01(normalizedTime) * _director.duration;
            _director.Evaluate();
        }

        public void Snap(bool raised)
        {
            if (_director.playableGraph.IsValid())
                _director.Stop();

            Transform pose = raised ? _raisedPose : _closedPose;
            _roof.SetPositionAndRotation(pose.position, pose.rotation);
        }

        private bool IsIndependentPose(Transform pose)
        {
            return pose != null && pose != _roof && !pose.IsChildOf(_roof);
        }
    }
}
