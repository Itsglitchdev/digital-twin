using System;
using System.Collections.Generic;
using DigitalTwin.Camera;
using DigitalTwin.Cctv;
using DigitalTwin.Core;
using DigitalTwin.Data;
using UnityEngine;
#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DigitalTwin.Views
{
    // Coordinates view transitions and keeps the roof, lighting, and camera in sync.
    public sealed class ViewController : MonoBehaviour
    {
        [Serializable]
        private sealed class ViewSetup
        {
            [SerializeField] private ViewState _state;
            [SerializeField] private Transform _cameraPose;
            [SerializeField] private bool _roofRaised;

            public ViewState State => _state;
            public Transform CameraPose => _cameraPose;
            public bool RoofRaised => _roofRaised;
        }

        [SerializeField] private RoofController _roof;
        [SerializeField] private ViewCameraController _viewCamera;
        [SerializeField] private InteriorLightsController _interiorLights;
        [SerializeField, Min(0.1f)] private float _transitionSeconds = 2.4f;
        [SerializeField] private ViewSetup[] _views = Array.Empty<ViewSetup>();

#if UNITY_EDITOR
        [Header("Temporary Play Mode Debug")]
        [Tooltip("Opt in to the Editor-only H and I shortcuts and debug menu commands.")]
        [SerializeField] private bool _enableTemporaryDebugControls;
#endif

        private readonly ViewStateMachine _states = new ViewStateMachine();
        private readonly Dictionary<ViewState, ViewSetup> _viewByState = new Dictionary<ViewState, ViewSetup>();
        private (Pose Camera, bool RoofRaised) _from;
        private (Pose Camera, bool RoofRaised) _to;
        private (Pose Camera, bool RoofRaised) _stableView;
        private ZoneDefinition _destinationZone;
        private CctvPointDefinition _destinationCctv;
        private float _defaultFieldOfView;
        private float _stableFieldOfView;
        private float _destinationFieldOfView;
        private float _progress;
        private bool _configured;
        private Behaviour _zonePanel;
        private Behaviour _cctvPanel;

        public event Action Changed
        {
            add => _states.Changed += value;
            remove => _states.Changed -= value;
        }

        public ViewState CurrentState => _states.CurrentState;
        public bool IsTransitioning => _states.IsTransitioning;
        public ZoneDefinition CurrentZone { get; private set; }
        public CctvPointDefinition CurrentCctv { get; private set; }

        private void Awake()
        {
            _configured = TryConfigureViews();
            if (!_configured)
                return;

            _stableView = ToPose(_viewByState[ViewState.Home]);
            _stableFieldOfView = _defaultFieldOfView = _viewCamera.FieldOfView;
            ApplyView(_stableView, _stableFieldOfView);
        }

        public void RequestHome()
        {
            RequestView(ViewState.Home);
        }

        public void RequestInterior()
        {
            RequestView(ViewState.Interior);
        }

        public void RequestView(ViewState target)
        {
            if (target != ViewState.Zone && target != ViewState.Cctv &&
                _viewByState.TryGetValue(target, out ViewSetup destination))
                BeginTransition(target, ToPose(destination), null);
        }

        public void RequestZone(ZoneDefinition zone, Transform factory)
        {
            if (!_zonePanel || !_zonePanel.enabled || CurrentState != ViewState.Interior ||
                IsTransitioning || zone == null || factory == null)
                return;

            Pose local = zone.CameraPose;
            var world = new Pose(factory.TransformPoint(local.position), factory.rotation * local.rotation);
            BeginTransition(ViewState.Zone, (world, true), zone);
        }

        public bool CanSelectCctv => _cctvPanel && _cctvPanel.enabled && _configured && isActiveAndEnabled && !IsTransitioning &&
            (CurrentState == ViewState.Interior || CurrentState == ViewState.Zone);

        internal void SetDestinationPanels(Behaviour zonePanel, Behaviour cctvPanel)
        {
            _zonePanel = zonePanel;
            _cctvPanel = cctvPanel;
        }

        public bool TryRequestCctv(CctvPointDefinition point)
        {
            return CanSelectCctv && point && point.Zone &&
                BeginTransition(ViewState.Cctv, (point.CameraPose, true), null, point);
        }

        private static (Pose Camera, bool RoofRaised) ToPose(ViewSetup setup)
        {
            return (new Pose(setup.CameraPose.position, setup.CameraPose.rotation), setup.RoofRaised);
        }

        private bool BeginTransition(ViewState target, (Pose Camera, bool RoofRaised) destination,
            ZoneDefinition zone, CctvPointDefinition cctv = null)
        {
            if (!_configured || !isActiveAndEnabled)
                return false;

            try
            {
                return _states.TryBeginTransition(target, () => InitializeTransition(destination, zone, cctv));
            }
            catch (Exception error)
            {
                Debug.LogException(error, this);
                RestoreStableView();
                return false;
            }
        }

        private void InitializeTransition((Pose Camera, bool RoofRaised) destination, ZoneDefinition zone,
            CctvPointDefinition cctv)
        {
            _from = _stableView;
            _to = destination;
            _destinationZone = zone;
            _destinationCctv = cctv;
            _destinationFieldOfView = cctv ? cctv.FieldOfView : _defaultFieldOfView;
            _progress = 0f;
            if (_from.RoofRaised != _to.RoofRaised)
            {
                _interiorLights.SetLit(false);
                _roof.BeginSampling();
                SampleRoof();
            }
        }

        private void Update()
        {
#if UNITY_EDITOR
            ReadTemporaryDebugKeys();
#endif

            if (!_states.IsTransitioning)
                return;

            try
            {
                _progress = Mathf.Min(1f, _progress + Time.unscaledDeltaTime / _transitionSeconds);
                if (_from.RoofRaised != _to.RoofRaised)
                    SampleRoof();

                _viewCamera.Blend(_from.Camera, _to.Camera, _progress, _destinationFieldOfView, _stableFieldOfView);
                if (_progress >= 1f)
                    FinishTransition();
            }
            catch (Exception error)
            {
                Debug.LogException(error, this);
                RestoreStableView();
            }
        }

        private void FinishTransition()
        {
            ApplyView(_to, _destinationFieldOfView);
            var previousZone = CurrentZone;
            var previousCctv = CurrentCctv;
            CurrentZone = _destinationZone;
            CurrentCctv = _destinationCctv;
            try
            {
                _states.CompleteTransition();
            }
            catch
            {
                CurrentZone = previousZone;
                CurrentCctv = previousCctv;
                throw;
            }

            _stableView = _to;
            _stableFieldOfView = _destinationFieldOfView;
            _destinationZone = null;
            _destinationCctv = null;
        }

        private void OnDisable()
        {
            if (_states.IsTransitioning)
                RestoreStableView();
        }

        private void RestoreStableView()
        {
            _destinationZone = null;
            _destinationCctv = null;
            TryRestore(() => _roof.Snap(_stableView.RoofRaised));
            TryRestore(() => _viewCamera.Snap(_stableView.Camera));
            TryRestore(() => _viewCamera.FieldOfView = _stableFieldOfView);
            TryRestore(() => _interiorLights.SetLit(_stableView.RoofRaised));
            TryRestore(() => _states.CancelTransition());
        }

        private void TryRestore(Action restore)
        {
            try
            {
                restore();
            }
            catch (Exception error)
            {
                Debug.LogException(error, this);
            }
        }

        private bool TryConfigureViews()
        {
            if (!_roof) return Invalid(this, "Roof is unassigned");
            string roofError = _roof.ConfigurationError();
            if (roofError != null) return Invalid(_roof, roofError);
            if (!_viewCamera) return Invalid(this, "View Camera is unassigned");
            if (!_viewCamera.HasCamera) return Invalid(_viewCamera, "Camera is unassigned");
            if (!_interiorLights) return Invalid(this, "Interior Lights is unassigned");
            if (!_interiorLights.IsConfigured) return Invalid(_interiorLights, "Light Switch is unassigned");
            if (_transitionSeconds <= 0f) return Invalid(this, "Transition Seconds must be positive");

            foreach (ViewSetup view in _views)
            {
                if (view == null) return Invalid(this, "Views contains an empty entry");
                if (!_viewCamera.CanUsePose(view.CameraPose))
                    return Invalid(this, $"Views[{view.State}].Camera Pose is unassigned or follows the camera");
                if (!_viewByState.TryAdd(view.State, view))
                    return Invalid(this, $"Views contains duplicate {view.State} entries");
            }

            if (!_viewByState.TryGetValue(ViewState.Home, out ViewSetup home) || home.RoofRaised)
                return Invalid(this, "Views needs Home with Roof Raised off");
            if (!_viewByState.TryGetValue(ViewState.Interior, out ViewSetup interior) || !interior.RoofRaised)
                return Invalid(this, "Views needs Interior with Roof Raised on");
            return true;
        }

        private static bool Invalid(Component owner, string problem)
        {
            Debug.LogError($"{owner.GetType().Name}: {problem} on {owner.name}", owner);
            return false;
        }

        private void SampleRoof()
        {
            _roof.Sample(_to.RoofRaised ? _progress : 1f - _progress);
        }

        private void ApplyView((Pose Camera, bool RoofRaised) view, float fieldOfView)
        {
            _roof.Snap(view.RoofRaised);
            _viewCamera.Snap(view.Camera);
            _viewCamera.FieldOfView = fieldOfView;
            _interiorLights.SetLit(view.RoofRaised);
        }

#if UNITY_EDITOR
        private void ReadTemporaryDebugKeys()
        {
            if (!_enableTemporaryDebugControls) return;
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            bool home = keyboard.hKey.wasPressedThisFrame;
            bool interior = keyboard.iKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            bool home = Input.GetKeyDown(KeyCode.H);
            bool interior = Input.GetKeyDown(KeyCode.I);
#else
            return;
#endif
#if ENABLE_INPUT_SYSTEM || ENABLE_LEGACY_INPUT_MANAGER
            if (home || interior)
                RequestView(home ? ViewState.Home : ViewState.Interior);
#endif
        }

        [ContextMenu("Temporary Debug/Go Home")]
        private void DebugGoHome()
        {
            if (Application.isPlaying && _enableTemporaryDebugControls)
                RequestHome();
        }

        [ContextMenu("Temporary Debug/Open Interior")]
        private void DebugOpenInterior()
        {
            if (Application.isPlaying && _enableTemporaryDebugControls)
                RequestInterior();
        }
#endif
    }
}
