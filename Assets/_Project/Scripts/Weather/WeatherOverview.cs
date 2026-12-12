using System.Globalization;
using TMPro;
using UnityEngine;

namespace DigitalTwin.Weather
{
    public sealed class WeatherOverview : MonoBehaviour
    {
        [SerializeField] private WeatherService _service;
        [SerializeField] private WeatherIconGraphic _icon;
        [SerializeField] private TMP_Text _place;
        [SerializeField] private TMP_Text _temperature;
        [SerializeField] private TMP_Text _humidity;
        [SerializeField] private TMP_Text _condition;
        [SerializeField] private TMP_Text _status;

        private void OnEnable()
        {
            _service.Changed += Render;
            Render(_service.Current);
        }

        private void OnDisable()
        {
            _service.Changed -= Render;
        }

        private void Render(WeatherSnapshot snapshot)
        {
            _place.text = snapshot.PlaceName;
            _temperature.text = snapshot.TemperatureCelsius.HasValue
                ? $"{snapshot.TemperatureCelsius.Value:F1} °C" : "--";
            _humidity.text = snapshot.RelativeHumidity.HasValue ? $"{snapshot.RelativeHumidity.Value:F0}%" : "--";
            _condition.text = snapshot.ConditionLabel;
            _icon.Show(snapshot.IconId);

            string time = snapshot.Timestamp?.ToString("HH:mm", CultureInfo.InvariantCulture);
            _status.text = snapshot.IsOffline
                ? (time == null ? "Offline - last updated --" : $"Offline - last updated {time}")
                : (time == null ? "Fetching weather…" : $"Last updated {time}");
            _status.color = snapshot.IsOffline
                ? new Color32(251, 191, 95, 255) : new Color32(170, 190, 209, 255);
        }
    }
}
