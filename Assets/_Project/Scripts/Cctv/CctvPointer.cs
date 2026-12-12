using DigitalTwin.UI;
using DigitalTwin.Views;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DigitalTwin.Cctv
{
    [DisallowMultipleComponent]
    public sealed class CctvPointer : MonoBehaviour
    {
        [SerializeField] private ViewController _views;
        [SerializeField] private UnityEngine.Camera _camera;
        [SerializeField] private CctvPoint[] _points;

        private readonly UiPointerBlocker _ui = new UiPointerBlocker();
        private ICameraFeedBridge _bridge;
        private CctvPoint _hovered;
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
            CctvPoint picked = null;
            float best = CctvPoint.HitRadiusPixels * CctvPoint.HitRadiusPixels;
            foreach (CctvPoint point in _points)
            {
                if (!point || !point.TryProject(_camera, out var screen))
                    continue;

                float distance = (position - (Vector2)screen).sqrMagnitude;
                if (distance >= best)
                    continue;

                best = distance;
                picked = point;
            }
            return picked;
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
            foreach (CctvPoint point in _points)
                if (point)
                    point.Draw(_camera, false, false);
        }
    }
}
