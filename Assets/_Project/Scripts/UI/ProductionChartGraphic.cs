using System.Collections.Generic;
using DigitalTwin.Data;
using UnityEngine;
using UnityEngine.UI;

namespace DigitalTwin.UI
{
    public sealed class ProductionChartGraphic : MaskableGraphic
    {
        internal static readonly Color32 Running = new Color32(95, 222, 181, 255);
        internal static readonly Color32 Idle = new Color32(251, 191, 95, 255);
        internal static readonly Color32 Fault = new Color32(252, 118, 124, 255);
        internal static readonly Color32 Offline = new Color32(138, 159, 180, 255);

        private MachineStatusCounts _machines;
        private IReadOnlyList<float> _rates;

        public void ShowDonut(MachineStatusCounts machines)
        {
            _machines = machines;
            _rates = null;
            SetVerticesDirty();
        }

        public void ShowSparkline(IReadOnlyList<float> rates)
        {
            _rates = rates;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_rates == null)
                DrawDonut(mesh);
            else
                DrawSparkline(mesh);
        }

        private void DrawDonut(VertexHelper mesh)
        {
            Rect rect = rectTransform.rect;
            float radius = Mathf.Min(rect.width, rect.height) * 0.5f;
            float start = Mathf.PI / 2f;
            int total = _machines.Total;
            if (total == 0)
                return;

            DrawSegment(mesh, rect.center, radius, ref start, _machines.Running, total, Running);
            DrawSegment(mesh, rect.center, radius, ref start, _machines.Idle, total, Idle);
            DrawSegment(mesh, rect.center, radius, ref start, _machines.Fault, total, Fault);
            DrawSegment(mesh, rect.center, radius, ref start, _machines.Offline, total, Offline);
        }

        private static void DrawSegment(VertexHelper mesh, Vector2 center, float radius, ref float start,
            int count, int total, Color32 color)
        {
            if (count <= 0)
                return;

            float sweep = Mathf.PI * 2f * count / total;
            int steps = Mathf.CeilToInt(64f * count / total);
            for (int i = 0; i < steps; i++)
            {
                Vector2 a = Direction(start - sweep * i / steps) * radius;
                Vector2 b = Direction(start - sweep * (i + 1) / steps) * radius;
                Quad(mesh, center + a, center + b, center + b * 0.68f, center + a * 0.68f, color);
            }
            start -= sweep;
        }

        private void DrawSparkline(VertexHelper mesh)
        {
            if (_rates.Count < 2)
                return;

            float min = _rates[0];
            float max = min;
            foreach (float rate in _rates)
            {
                min = Mathf.Min(min, rate);
                max = Mathf.Max(max, rate);
            }
            float middle = (max + min) * 0.5f;
            float halfSpan = Mathf.Max(10f, (max - min) * 0.6f);
            Rect rect = rectTransform.rect;
            for (int i = 1; i < _rates.Count; i++)
            {
                Vector2 a = Point(rect, i - 1, middle, halfSpan);
                Vector2 b = Point(rect, i, middle, halfSpan);
                Vector2 delta = (b - a).normalized;
                Vector2 edge = new Vector2(-delta.y, delta.x) * 1.1f;
                Quad(mesh, a - edge, b - edge, b + edge, a + edge, new Color32(105, 190, 250, 255));
            }
        }

        private Vector2 Point(Rect rect, int index, float middle, float halfSpan)
        {
            return new Vector2(Mathf.Lerp(rect.xMin + 1f, rect.xMax - 1f, (float)index / (_rates.Count - 1)),
                rect.center.y + (_rates[index] - middle) / halfSpan * Mathf.Max(0f, rect.height * 0.5f - 2f));
        }

        private static Vector2 Direction(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero);
            mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero);
            mesh.AddVert(d, color, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
