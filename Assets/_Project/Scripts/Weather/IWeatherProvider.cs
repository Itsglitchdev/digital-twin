using System;
using System.Collections;

namespace DigitalTwin.Weather
{
    public interface IWeatherProvider
    {
        // Calls complete with null when the request or response fails.
        IEnumerator Fetch(float latitude, float longitude, string placeName, Action<WeatherSnapshot> complete);
    }
}
