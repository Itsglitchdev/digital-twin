using UnityEngine;
using UnityEngine.UI;

namespace DigitalTwin.Cctv
{
    // Creates and positions the world-space icon for a CCTV viewpoint.
    [DisallowMultipleComponent]
    public sealed class CctvPoint : MonoBehaviour
    {
        [SerializeField] private CctvPointDefinition _definition;

        public CctvPointDefinition Definition => _definition;
        public const float HitRadiusPixels = 32f;
        private const float IconSizePixels = 48f;
        private RectTransform _billboard;
        private Image _face;

        private void Awake()
        {
            var canvasObject = new GameObject("Camera icon", typeof(RectTransform), typeof(Canvas));
            canvasObject.layer = gameObject.layer;
            _billboard = (RectTransform)canvasObject.transform;
            _billboard.SetParent(transform, false);
            _billboard.sizeDelta = Vector2.one * IconSizePixels;
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

            Block("Frame", new Vector2(48, 48), Vector2.zero, new Color32(136, 202, 228, 255));
            _face = Block("Background", new Vector2(44, 44), Vector2.zero, Color.black);
            var glyph = new Color32(230, 246, 255, 255);
            Block("Camera body", new Vector2(22, 15), new Vector2(-4, -1), glyph);
            var lens = Block("Lens", new Vector2(10, 10), new Vector2(12, -1), glyph);
            lens.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            Block("Indicator", new Vector2(4, 4), new Vector2(-13, 12), new Color32(96, 230, 186, 255));
            canvasObject.SetActive(false);
        }

        private Image Block(string label, Vector2 size, Vector2 position, Color color)
        {
            var image = new GameObject(label, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.gameObject.layer = gameObject.layer;
            RectTransform rect = image.rectTransform;
            rect.SetParent(_billboard, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        internal bool TryProject(UnityEngine.Camera camera, out Vector3 screen)
        {
            screen = default;
            if (!isActiveAndEnabled || !_definition || !_definition.Zone ||
                (camera.cullingMask & (1 << gameObject.layer)) == 0)
                return false;

            screen = camera.WorldToScreenPoint(_definition.WorldPosition);
            return screen.z > camera.nearClipPlane && screen.z < camera.farClipPlane &&
                camera.pixelRect.Contains((Vector2)screen);
        }

        internal void Draw(UnityEngine.Camera camera, bool visible, bool hovered)
        {
            if (!_billboard)
                return;

            Vector3 screen = default;
            bool show = visible && TryProject(camera, out screen);
            if (_billboard.gameObject.activeSelf != show)
                _billboard.gameObject.SetActive(show);
            if (!show)
                return;

            float halfHeight = camera.orthographic ? camera.orthographicSize :
                screen.z * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * 0.5f);
            _billboard.SetPositionAndRotation(_definition.WorldPosition, camera.transform.rotation);
            _billboard.localScale = Vector3.one * (2f * halfHeight / Mathf.Max(1, camera.pixelHeight));
            _face.color = hovered ? new Color32(21, 111, 119, 255) : new Color32(20, 37, 59, 255);
        }
    }
}
