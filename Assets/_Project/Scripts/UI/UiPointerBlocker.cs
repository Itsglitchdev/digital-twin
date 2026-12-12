using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DigitalTwin.UI
{
    internal sealed class UiPointerBlocker
    {
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private EventSystem _eventSystem;
        private PointerEventData _pointer;

        public bool IsOverUi(Vector2 position)
        {
            var current = EventSystem.current;
            if (!current)
                return false;

            if (current != _eventSystem)
            {
                _eventSystem = current;
                _pointer = new PointerEventData(current);
            }

            _pointer.Reset();
            _pointer.position = position;
            current.RaycastAll(_pointer, _hits);
            foreach (RaycastResult hit in _hits)
                if (hit.module is GraphicRaycaster)
                    return true;
            return false;
        }
    }
}
