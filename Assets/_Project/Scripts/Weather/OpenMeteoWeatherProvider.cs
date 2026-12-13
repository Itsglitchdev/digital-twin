using System;
using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

namespace DigitalTwin.Weather
{
    // Fetches and validates current conditions from Open-Meteo.
    public sealed class OpenMeteoWeatherProvider : IWeatherProvider
    {
        private const int TimeoutSeconds = 10;
        private static readonly Regex CurrentBlock = new Regex("\"current\"\\s*:\\s*\\{([^{}]*)\\}");

        public IEnumerator Fetch(float latitude, float longitude, string placeName, Action<WeatherSnapshot> complete)
        {
            string url = FormattableString.Invariant(
                $"https://api.open-meteo.com/v1/forecast?latitude={latitude}&longitude={longitude}&current=temperature_2m,relative_humidity_2m,weather_code,is_day&timezone=auto");
            using (var request = UnityWebRequest.Get(url))
            {
                request.timeout = TimeoutSeconds;
                double deadline = Time.realtimeSinceStartupAsDouble + TimeoutSeconds;
                var operation = request.SendWebRequest();
                while (!operation.isDone && Time.realtimeSinceStartupAsDouble < deadline)
                    yield return null;

                if (!operation.isDone)
                    request.Abort();

                complete(request.result == UnityWebRequest.Result.Success
                    ? Parse(request.downloadHandler.text, placeName)
                    : null);
            }
        }

        internal static WeatherSnapshot Parse(string json, string placeName)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;

            // JsonUtility converts null numbers to zero. Check the flat current block first.
            Match block = CurrentBlock.Match(json);
            if (!block.Success || !HasNumber(block.Groups[1].Value, "temperature_2m") ||
                !HasNumber(block.Groups[1].Value, "relative_humidity_2m") ||
                !HasNumber(block.Groups[1].Value, "weather_code") ||
                !HasNumber(block.Groups[1].Value, "is_day"))
                return null;

            var response = new Response { current = new Current() };
            try
            {
                JsonUtility.FromJsonOverwrite(json, response);
            }
            catch (ArgumentException)
            {
                return null;
            }

            var current = response.current;
            int offsetSeconds = response.utc_offset_seconds;
            if (current == null || float.IsNaN(current.temperature_2m) ||
                float.IsInfinity(current.temperature_2m) || !(current.relative_humidity_2m >= 0 &&
                current.relative_humidity_2m <= 100) || current.weather_code < 0 ||
                (current.is_day != 0 && current.is_day != 1) ||
                offsetSeconds < -50400 || offsetSeconds > 50400 || offsetSeconds % 60 != 0 ||
                !DateTime.TryParseExact(current.time, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var localTime))
                return null;

            long utcTicks = localTime.Ticks - (long)offsetSeconds * TimeSpan.TicksPerSecond;
            if (utcTicks < DateTime.MinValue.Ticks || utcTicks > DateTime.MaxValue.Ticks)
                return null;

            var (label, icon) = Condition(current.weather_code, current.is_day == 1);
            return new WeatherSnapshot(placeName, current.temperature_2m, current.relative_humidity_2m,
                label, icon, new DateTimeOffset(localTime, TimeSpan.FromSeconds(offsetSeconds)), false);
        }

        private static bool HasNumber(string block, string field)
        {
            return Regex.IsMatch(block, $"\"{field}\"\\s*:\\s*-?\\d+(?:\\.\\d+)?(?:[eE][+-]?\\d+)?\\s*(?=,|$)");
        }

        private static (string Label, WeatherIconId Icon) Condition(int code, bool isDay)
        {
            return code switch
            {
                0 => (isDay ? "Clear" : "Clear night", isDay ? WeatherIconId.Sun : WeatherIconId.Moon),
                1 => ("Mainly clear", WeatherIconId.PartlyCloudy),
                2 => ("Partly cloudy", WeatherIconId.PartlyCloudy),
                3 => ("Overcast", WeatherIconId.Cloudy),
                45 or 48 => ("Fog", WeatherIconId.Fog),
                51 or 53 or 55 => ("Drizzle", WeatherIconId.Drizzle),
                56 or 57 => ("Freezing drizzle", WeatherIconId.Drizzle),
                61 or 63 or 65 => ("Rain", WeatherIconId.Rain),
                66 or 67 => ("Freezing rain", WeatherIconId.Rain),
                80 or 81 or 82 => ("Rain showers", WeatherIconId.Rain),
                71 or 73 or 75 or 77 => ("Snow", WeatherIconId.Snow),
                85 or 86 => ("Snow showers", WeatherIconId.Snow),
                95 or 96 or 97 or 99 => ("Thunderstorm", WeatherIconId.Thunderstorm),
                _ => ("Unknown conditions", WeatherIconId.Unknown)
            };
        }

        [Serializable]
        private sealed class Response
        {
            public int utc_offset_seconds = int.MinValue;
            public Current current;
        }

        [Serializable]
        private sealed class Current
        {
            public string time;
            public float temperature_2m = float.NaN;
            public float relative_humidity_2m = float.NaN;
            public int weather_code = -1;
            public int is_day = -1;
        }
    }
}
