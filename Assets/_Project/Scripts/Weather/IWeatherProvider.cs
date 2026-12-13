using System;
using System.Collections;

namespace DigitalTwin.Weather
{
    public interface IWeatherProvider
    {
        IEnumerator Fetch(float latitude, float longitude, string placeName, Action<WeatherSnapshot> complete);
    }
}
