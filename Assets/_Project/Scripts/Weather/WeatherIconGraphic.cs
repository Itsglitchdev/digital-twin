using UnityEngine;
using UnityEngine.UI;

namespace DigitalTwin.Weather
{
    // Draws the dashboard weather icon using UI geometry.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WeatherIconGraphic : MaskableGraphic
    {
        private static readonly Color32 Sunlight = new Color32(255, 203, 100, 255);
        private static readonly Color32 CloudColor = new Color32(207, 229, 250, 255);
        private static readonly Color32 Water = new Color32(111, 197, 252, 255);
        private WeatherIconId _icon;

        public void Show(WeatherIconId icon)
        {
            if (_icon == icon)
                return;
            _icon = icon;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            switch (_icon)
            {
                case WeatherIconId.Sun:
                    Sun(mesh, Vector2.zero, 7f);
                    break;
                case WeatherIconId.Moon:
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i * Mathf.PI / 16f;
                        float b = (i + 1) * Mathf.PI / 16f;
                        Quad(mesh, MoonPoint(a, 12f), MoonPoint(a, 3f),
                            MoonPoint(b, 3f), MoonPoint(b, 12f), CloudColor);
                    }
                    break;
                case WeatherIconId.PartlyCloudy:
                    Sun(mesh, new Vector2(6f, 6f), 5f);
                    Cloud(mesh, new Vector2(-4f, -3f));
                    break;
                case WeatherIconId.Cloudy:
                    Cloud(mesh, Vector2.zero);
                    break;
                case WeatherIconId.Fog:
                    Cloud(mesh, new Vector2(0f, 5f));
                    Line(mesh, new Vector2(-13f, -6f), new Vector2(13f, -6f), 2f, Water);
                    Line(mesh, new Vector2(-9f, -11f), new Vector2(9f, -11f), 2f, Water);
                    break;
                case WeatherIconId.Drizzle:
                case WeatherIconId.Rain:
                case WeatherIconId.Snow:
                case WeatherIconId.Thunderstorm:
                    Cloud(mesh, new Vector2(0f, 5f));
                    DrawPrecipitation(mesh);
                    break;
            }
        }

        private void DrawPrecipitation(VertexHelper mesh)
        {
            if (_icon == WeatherIconId.Thunderstorm)
            {
                Line(mesh, new Vector2(3f, 0f), new Vector2(-3f, -7f), 3f, Sunlight);
                Line(mesh, new Vector2(-3f, -7f), new Vector2(4f, -7f), 3f, Sunlight);
                Line(mesh, new Vector2(4f, -7f), new Vector2(-1f, -14f), 3f, Sunlight);
                return;
            }

            for (int x = -8; x <= 8; x += 8)
            {
                if (_icon == WeatherIconId.Snow)
                    Disc(mesh, new Vector2(x, -8f), 2f, CloudColor);
                else
                    Line(mesh, new Vector2(x + 1f, -5f),
                        new Vector2(x - 1f, _icon == WeatherIconId.Rain ? -13f : -9f), 2f, Water);
            }
        }

        private static Vector2 MoonPoint(float angle, float width)
        {
            return new Vector2(-Mathf.Sin(angle) * width + 3f, Mathf.Cos(angle) * 12f);
        }

        private void Sun(VertexHelper mesh, Vector2 center, float radius)
        {
            Disc(mesh, center, radius, Sunlight);
            for (int i = 0; i < 8; i++)
            {
                Vector2 direction = Direction(i * Mathf.PI / 4f);
                Line(mesh, center + direction * (radius + 2f), center + direction * (radius + 5f),
                    1.6f, Sunlight);
            }
        }

        private void Cloud(VertexHelper mesh, Vector2 center)
        {
            Disc(mesh, center + new Vector2(-8f, -1f), 5f, CloudColor);
            Disc(mesh, center + new Vector2(0f, 3f), 7f, CloudColor);
            Disc(mesh, center + new Vector2(7f, -1f), 5f, CloudColor);
            Line(mesh, center + new Vector2(-8f, -3.5f), center + new Vector2(7f, -3.5f), 5f, CloudColor);
        }

        private void Disc(VertexHelper mesh, Vector2 center, float radius, Color32 tint)
        {
            int start = mesh.currentVertCount;
            AddVertex(mesh, center, tint);
            for (int i = 0; i < 20; i++)
                AddVertex(mesh, center + radius * Direction(i * Mathf.PI / 10f), tint);
            for (int i = 0; i < 20; i++)
                mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % 20);
        }

        private void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color32 tint)
        {
            Vector2 direction = (b - a).normalized;
            Vector2 edge = new Vector2(-direction.y, direction.x) * width * 0.5f;
            Quad(mesh, a - edge, b - edge, b + edge, a + edge, tint);
        }

        private void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 tint)
        {
            int start = mesh.currentVertCount;
            AddVertex(mesh, a, tint);
            AddVertex(mesh, b, tint);
            AddVertex(mesh, c, tint);
            AddVertex(mesh, d, tint);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        private void AddVertex(VertexHelper mesh, Vector2 point, Color32 tint)
        {
            Rect rect = rectTransform.rect;
            float scale = Mathf.Min(rect.width, rect.height) / 36f;
            mesh.AddVert(rect.center + point * scale, (Color)tint * color, Vector2.zero);
        }

        private static Vector2 Direction(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }
}
