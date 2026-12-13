using DigitalTwin.UI;
using DigitalTwin.Views;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DigitalTwin.Cctv
{
    // Handles hover and selection for visible CCTV icons.
    [DisallowMultipleComponent]
    public sealed class CctvPointer : MonoBehaviour
    {
        [SerializeField] private ViewController _views;
        [SerializeField] private UnityEngine.Camera _camera;
        [SerializeField] private CctvPoint[] _points;
        [SerializeField] private LayerMask _occlusionLayers = Physics.DefaultRaycastLayers;

        private readonly UiPointerBlocker _ui = new UiPointerBlocker();
        private ICameraFeedBridge _bridge;
        private CctvPoint _hovered;
        private int _lastPickFrame = -1;
        private Vector2 _lastPickPosition;
        private CctvPoint _lastPick;
        private bool CanPick => _camera && _views && _views.CanSelectCctv;

        private void Awake()
        {
            _bridge = CameraFeedBridge.Create();
        }

        public bool IsOverIcon(Vector2 position)
        {
            return isActiveAndEnabled && CanPick && Pick(position);
        }

        private void Update()
        {
            _hovered = null;
            var mouse = Mouse.current;
            if (!CanPick || mouse == null)
                return;

            Vector2 position = mouse.position.ReadValue();
            if (!_camera.pixelRect.Contains(position) || _ui.IsOverUi(position))
                return;

            _hovered = Pick(position);
            if (_hovered && mouse.leftButton.wasPressedThisFrame)
                Select(_hovered);
        }

        private void Select(CctvPoint point)
        {
            if (_views.TryRequestCctv(point.Definition))
                _bridge.NotifyClick(point.Definition);
        }

        private CctvPoint Pick(Vector2 position)
        {
            if (_lastPickFrame == Time.frameCount && _lastPickPosition == position)
                return _lastPick;

            CctvPoint picked = null;
            float best = CctvPoint.HitRadiusPixels * CctvPoint.HitRadiusPixels;
            foreach (CctvPoint point in _points)
            {
                if (!point || !point.TryProject(_camera, out var screen))
                    continue;

                float distance = (position - (Vector2)screen).sqrMagnitude;
                if (distance >= best || IsOccluded(point, screen))
                    continue;

                best = distance;
                picked = point;
            }
            _lastPickFrame = Time.frameCount;
            _lastPickPosition = position;
            _lastPick = picked;
            return _lastPick;
        }

        private bool IsOccluded(CctvPoint point, Vector3 screen)
        {
            const float EndpointClearance = 0.025f;
            Ray ray = _camera.ScreenPointToRay(screen);
            float distance = Vector3.Dot(point.Definition.WorldPosition - ray.origin, ray.direction) - EndpointClearance;
            // The existing factory pick boxes are trigger colliders.
            return distance > 0f && Physics.Raycast(ray, distance, _occlusionLayers, QueryTriggerInteraction.Collide);
        }

        private void LateUpdate()
        {
            bool visible = CanPick;
            foreach (CctvPoint point in _points)
                if (point)
                    point.Draw(_camera, visible, point == _hovered);
        }

        private void OnDisable()
        {
            _lastPickFrame = -1;
            foreach (CctvPoint point in _points)
                if (point)
                    point.Draw(_camera, false, false);
        }
    }
}
