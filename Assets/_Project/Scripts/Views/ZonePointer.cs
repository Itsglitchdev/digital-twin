using System;
using System.Collections.Generic;
using DigitalTwin.Core;
using DigitalTwin.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DigitalTwin.Views
{
    [DisallowMultipleComponent]
    public sealed class ZonePointer : MonoBehaviour
    {
        [Serializable]
        private sealed class ZoneVisuals
        {
            [SerializeField] private ZoneDefinition _zone;
            [SerializeField] private Renderer[] _renderers;

            public ZoneDefinition Zone => _zone;
            public Renderer[] Renderers => _renderers;
        }

        [SerializeField] private ViewController _views;
        [SerializeField] private UnityEngine.Camera _camera;
        [SerializeField] private Transform _factory;
        [SerializeField] private LayerMask _pickLayer;
        [SerializeField] private ZoneVisuals[] _zones;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color Tint = new Color(0.2f, 0.85f, 1f);

        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();
        private readonly List<(Renderer Renderer, int Index, MaterialPropertyBlock Original)> _tinted =
            new List<(Renderer, int, MaterialPropertyBlock)>();
        private MaterialPropertyBlock _working;
        private PointerEventData _pointerData;
        private ZoneDefinition _highlight;

        private void Awake()
        {
            _working = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (!_views || !_camera || !_factory)
                return;

            if (_views.CurrentState != ViewState.Interior || _views.IsTransitioning)
            {
                Highlight(_views.IsTransitioning ? null : _views.CurrentZone);
                return;
            }

            var mouse = Mouse.current;
            if (mouse == null)
            {
                Highlight(null);
                return;
            }

            Vector2 position = mouse.position.ReadValue();
            ZoneDefinition zone = Pick(position);
            Highlight(zone);
            if (zone && mouse.leftButton.wasPressedThisFrame)
                _views.RequestZone(zone, _factory);
        }

        private ZoneDefinition Pick(Vector2 position)
        {
            if (!_camera.pixelRect.Contains(position) || IsOverUi(position))
                return null;

            Ray ray = _camera.ScreenPointToRay(position);
            return Physics.Raycast(ray, out RaycastHit hit, _camera.farClipPlane, _pickLayer, QueryTriggerInteraction.Collide) &&
                hit.collider.TryGetComponent(out ZoneSelectable target) && target.isActiveAndEnabled ? target.Zone : null;
        }

        private bool IsOverUi(Vector2 position)
        {
            var events = EventSystem.current;
            if (events == null)
                return false;

            if (_pointerData == null)
                _pointerData = new PointerEventData(events);
            _pointerData.Reset();
            _pointerData.position = position;
            _uiHits.Clear();
            events.RaycastAll(_pointerData, _uiHits);
            foreach (RaycastResult hit in _uiHits)
                if (hit.module is GraphicRaycaster)
                    return true;
            return false;
        }

        private void Highlight(ZoneDefinition zone)
        {
            if (_highlight == zone)
                return;

            ClearHighlight();
            if (!zone)
                return;

            _highlight = zone;
            foreach (ZoneVisuals group in _zones)
            {
                if (group.Zone != zone)
                    continue;

                foreach (Renderer renderer in group.Renderers)
                    if (renderer)
                        TintRenderer(renderer);
                break;
            }
        }

        private void TintRenderer(Renderer renderer)
        {
            var materials = renderer.sharedMaterials;
            for (int index = 0; index < materials.Length; index++)
            {
                Material material = materials[index];
                if (!material || !material.HasProperty(BaseColor))
                    continue;

                var original = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(original, index);
                renderer.GetPropertyBlock(_working, index);
                if (_working.isEmpty)
                    renderer.GetPropertyBlock(_working);

                Color color = _working.HasColor(BaseColor) ? _working.GetColor(BaseColor) : material.GetColor(BaseColor);
                Color tinted = Color.Lerp(color, Tint, 0.55f);
                tinted.a = color.a;
                _working.SetColor(BaseColor, tinted);
                renderer.SetPropertyBlock(_working, index);
                _tinted.Add((renderer, index, original));
            }
        }

        private void ClearHighlight()
        {
            foreach (var entry in _tinted)
                if (entry.Renderer)
                    entry.Renderer.SetPropertyBlock(entry.Original.isEmpty ? null : entry.Original, entry.Index);
            _tinted.Clear();
            _highlight = null;
        }

        private void OnDisable()
        {
            ClearHighlight();
        }
    }
}
