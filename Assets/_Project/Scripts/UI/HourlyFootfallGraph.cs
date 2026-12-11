using System.Collections.Generic;
using DigitalTwin.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigitalTwin.UI
{
    public sealed class HourlyFootfallGraph : MonoBehaviour
    {
        [SerializeField] private RectTransform _plot;
        [SerializeField] private TMP_Text _maximumLabel;
        [SerializeField] private TMP_Text _midpointLabel;
        [SerializeField] private Color _barColor = new Color32(83, 145, 200, 255);
        [SerializeField] private Color _currentHourColor = new Color32(93, 222, 182, 255);

        private Image[] _bars;

        public void Render(IReadOnlyList<int> hourly, int currentHour)
        {
            if (_bars == null)
                CreateBars();

            int peak = 0;
            for (int hour = 0; hour < ZoneSnapshot.HoursPerDay; hour++)
                peak = Mathf.Max(peak, hourly[hour]);

            int maximum = Mathf.Max(10, Mathf.CeilToInt(peak / 10f) * 10);
            _maximumLabel.SetText("{0}", maximum);
            _midpointLabel.SetText("{0}", maximum / 2);

            for (int hour = 0; hour < _bars.Length; hour++)
            {
                var bar = _bars[hour];
                var rect = bar.rectTransform;
                bool current = hour == currentHour;
                rect.anchorMax = new Vector2(rect.anchorMax.x, Mathf.Clamp01((float)hourly[hour] / maximum));
                rect.offsetMax = new Vector2(0f, current && hourly[hour] == 0 ? 2f : 0f);
                bar.color = current ? _currentHourColor : _barColor;
            }
        }

        private void CreateBars()
        {
            _bars = new Image[ZoneSnapshot.HoursPerDay];
            for (int hour = 0; hour < _bars.Length; hour++)
            {
                var rect = (RectTransform)new GameObject($"Hour {hour:00}", typeof(RectTransform)).transform;
                rect.SetParent(_plot, false);
                rect.anchorMin = new Vector2((hour + 0.12f) / _bars.Length, 0f);
                rect.anchorMax = new Vector2((hour + 0.88f) / _bars.Length, 0f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                var image = rect.gameObject.AddComponent<Image>();
                image.raycastTarget = false;
                _bars[hour] = image;
            }
        }
    }
}
