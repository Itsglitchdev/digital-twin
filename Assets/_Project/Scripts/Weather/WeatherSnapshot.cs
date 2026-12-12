using System;

namespace DigitalTwin.Weather
{
    public enum WeatherIconId
    {
        Unknown, Sun, Moon, PartlyCloudy, Cloudy, Fog, Drizzle, Rain, Snow, Thunderstorm
    }

    public sealed class WeatherSnapshot
    {
        public string PlaceName { get; }
        public float? TemperatureCelsius { get; }
        public float? RelativeHumidity { get; }
        public string ConditionLabel { get; }
        public WeatherIconId IconId { get; }
        public DateTimeOffset? Timestamp { get; }
        public bool IsOffline { get; }

        public WeatherSnapshot(string placeName, float? temperature, float? humidity, string conditionLabel,
            WeatherIconId iconId, DateTimeOffset? timestamp, bool isOffline)
        {
            PlaceName = placeName;
            TemperatureCelsius = temperature;
            RelativeHumidity = humidity;
            ConditionLabel = conditionLabel;
            IconId = iconId;
            Timestamp = timestamp;
            IsOffline = isOffline;
        }

        internal static WeatherSnapshot Pending(string placeName)
        {
            return new WeatherSnapshot(placeName, null, null, "--", WeatherIconId.Unknown, null, false);
        }

        internal WeatherSnapshot AsOffline()
        {
            return new WeatherSnapshot(PlaceName, TemperatureCelsius, RelativeHumidity, ConditionLabel,
                IconId, Timestamp, true);
        }
    }
}
