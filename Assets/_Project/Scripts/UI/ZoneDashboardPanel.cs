using System;
using System.Collections.Generic;
using DigitalTwin.Data;
using DigitalTwin.Views;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigitalTwin.UI
{
    public sealed class ZoneDashboardPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text _zoneName;
        [SerializeField] private TMP_Text _occupancy;
        [SerializeField] private TMP_Text _occupancyPercent;
        [SerializeField] private Slider _occupancySlider;
        [SerializeField] private Image _occupancyFill;
        [SerializeField] private TMP_Text _peakHours;
        [SerializeField] private TMP_Text _currentHour;
        [SerializeField] private HourlyFootfallGraph _graph;
        [SerializeField] private Button _back;
        [SerializeField] private Button _home;
        [SerializeField] private TMP_Text _transitionStatus;
        [SerializeField] private ZoneProductionPanel _production;

        private static readonly Color Green = new Color32(93, 222, 182, 255);
        private static readonly Color Amber = new Color32(251, 191, 95, 255);
        private static readonly Color Red = new Color32(252, 118, 124, 255);

        private ZoneDefinition _zone;
        private ViewController _views;
        private IFactoryDataProvider _provider;
        private ZoneSnapshot _lastSnapshot;
        private int _lastHour = -1;
        private double _nextRefresh;

        internal bool ValidateReferences()
        {
            return ReferenceValidation.Required(this, _zoneName, nameof(_zoneName)) &
                ReferenceValidation.Required(this, _occupancy, nameof(_occupancy)) &
                ReferenceValidation.Required(this, _occupancyPercent, nameof(_occupancyPercent)) &
                ReferenceValidation.Required(this, _occupancySlider, nameof(_occupancySlider)) &
                ReferenceValidation.Required(this, _occupancyFill, nameof(_occupancyFill)) &
                ReferenceValidation.Required(this, _peakHours, nameof(_peakHours)) &
                ReferenceValidation.Required(this, _currentHour, nameof(_currentHour)) &
                ReferenceValidation.Required(this, _graph, nameof(_graph)) &
                ReferenceValidation.Required(this, _back, nameof(_back)) &
                ReferenceValidation.Required(this, _home, nameof(_home)) &
                ReferenceValidation.Required(this, _transitionStatus, nameof(_transitionStatus)) &
                ReferenceValidation.Required(this, _production, nameof(_production));
        }

        public void Present(ZoneDefinition zone, IFactoryDataProvider provider, ViewController views, bool busy)
        {
            if (_zone != zone || !gameObject.activeSelf)
            {
                Close();
                _zone = zone;
                _provider = provider;
                _views = views;
                _zoneName.text = zone.DisplayName;
                gameObject.SetActive(true);
                Refresh();
            }

            _back.interactable = !busy;
            _home.interactable = !busy;
            _transitionStatus.gameObject.SetActive(busy);
        }

        public void Close()
        {
            gameObject.SetActive(false);
            _zone = null;
            _provider = null;
            _views = null;
            _lastSnapshot = null;
            _lastHour = -1;
        }

        private void OnEnable()
        {
            if (_views == null)
                return;
            _back.onClick.AddListener(_views.RequestInterior);
            _home.onClick.AddListener(_views.RequestHome);
        }

        private void OnDisable()
        {
            if (_views == null)
                return;
            _back.onClick.RemoveListener(_views.RequestInterior);
            _home.onClick.RemoveListener(_views.RequestHome);
        }

        private void Update()
        {
            if (_provider != null && Time.unscaledTimeAsDouble >= _nextRefresh)
                Refresh();
        }

        private void Refresh()
        {
            _nextRefresh = Time.unscaledTimeAsDouble + 0.25d;
            ZoneSnapshot snapshot = _provider.GetZoneSnapshot(_zone.Id, _zone.Capacity);
            if (_production)
                _production.Render(_provider.GetProductionSnapshot().GetZone(_zone.Id));
            int hour = DateTime.Now.Hour;
            if (ReferenceEquals(snapshot, _lastSnapshot) && hour == _lastHour)
                return;

            _lastSnapshot = snapshot;
            _lastHour = hour;
            float load = snapshot.Capacity > 0 ? (float)snapshot.Occupants / snapshot.Capacity : 0f;
            _occupancy.SetText("{0} / {1}", snapshot.Occupants, snapshot.Capacity);
            _occupancyPercent.SetText("{0}%", Mathf.RoundToInt(load * 100f));
            _occupancySlider.SetValueWithoutNotify(Mathf.Clamp01(load));
            var color = load >= 0.9f ? Red : load >= 0.7f ? Amber : Green;
            _occupancyFill.color = color;
            _occupancyPercent.color = color;
            _peakHours.text = FormatPeakHours(snapshot.HourlyFootfall);
            _currentHour.text = $"Current hour  {hour:00}:00";
            _graph.Render(snapshot.HourlyFootfall, hour);
        }

        private static string FormatPeakHours(IReadOnlyList<int> hourly)
        {
            int peak = 0;
            foreach (int visits in hourly)
                peak = Mathf.Max(peak, visits);
            if (peak == 0)
                return "No visits recorded";

            var ranges = new List<string>();
            for (int start = 0; start < hourly.Count; start++)
            {
                if (hourly[start] != peak)
                    continue;

                int end = start + 1;
                while (end < hourly.Count && hourly[end] == peak)
                    end++;
                ranges.Add($"{start:00}:00–{end:00}:00");
                start = end - 1;
            }
            return string.Join(", ", ranges);
        }
    }
}
