using DigitalTwin.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigitalTwin.UI
{
    public sealed class FactoryDashboardPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text _footfall;
        [SerializeField] private TMP_Text _occupancy;
        [SerializeField] private TMP_Text _occupancyStatus;
        [SerializeField] private Image _occupancyFill;
        [SerializeField] private TMP_Text _temperature;
        [SerializeField] private TMP_Text _humidity;
        [SerializeField] private TMP_Text _carbonDioxide;
        [SerializeField] private FactoryProductionPanel _production;

        public void RenderProduction(IFactoryDataProvider provider)
        {
            if (_production)
                _production.Render(provider.GetProductionSnapshot());
        }

        public bool IsConfigured =>
            _footfall != null && _occupancy != null && _occupancyStatus != null &&
            _occupancyFill != null && _temperature != null && _humidity != null && _carbonDioxide != null;

        internal bool ValidateReferences(UIPanelManager owner, string panel)
        {
            if (IsConfigured)
                return true;

            return ReferenceValidation.Required(owner, _footfall, $"{panel}.{nameof(_footfall)}") &
                ReferenceValidation.Required(owner, _occupancy, $"{panel}.{nameof(_occupancy)}") &
                ReferenceValidation.Required(owner, _occupancyStatus, $"{panel}.{nameof(_occupancyStatus)}") &
                ReferenceValidation.Required(owner, _occupancyFill, $"{panel}.{nameof(_occupancyFill)}") &
                ReferenceValidation.Required(owner, _temperature, $"{panel}.{nameof(_temperature)}") &
                ReferenceValidation.Required(owner, _humidity, $"{panel}.{nameof(_humidity)}") &
                ReferenceValidation.Required(owner, _carbonDioxide, $"{panel}.{nameof(_carbonDioxide)}");
        }

        public void Render(FactorySnapshot snapshot)
        {
            _footfall.text = snapshot.FootfallToday.ToString("N0");
            _temperature.text = $"{snapshot.TemperatureCelsius:F1} °C";
            _humidity.text = $"{snapshot.RelativeHumidityPercent:F0}%";
            _carbonDioxide.text = $"{snapshot.CarbonDioxidePpm:N0} ppm";

            if (snapshot.OccupancyCapacity <= 0)
            {
                _occupancy.text = $"{snapshot.Occupants:N0}";
                _occupancyStatus.text = "Capacity unavailable";
                _occupancyFill.fillAmount = 0f;
                return;
            }

            float occupied = (float)snapshot.Occupants / snapshot.OccupancyCapacity;
            _occupancy.text = $"{snapshot.Occupants:N0} / {snapshot.OccupancyCapacity:N0}";
            _occupancyFill.fillAmount = Mathf.Clamp01(occupied);
            _occupancyStatus.text = occupied switch
            {
                >= 1f => "At capacity",
                >= 0.85f => "Near capacity",
                _ => "Capacity available"
            };
        }
    }
}
