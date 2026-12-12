using System;
using System.Collections;
using UnityEngine;

namespace DigitalTwin.Weather
{
    [DisallowMultipleComponent]
    public sealed class WeatherService : MonoBehaviour
    {
        [SerializeField, Range(-90f, 90f)] private float _latitude = 12.97f;
        [SerializeField, Range(-180f, 180f)] private float _longitude = 77.59f;
        [SerializeField] private string _placeName = "Bengaluru";
        [SerializeField, Min(0.1f)] private float _refreshMinutes = 10f;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [Header("Debug Only")]
        [SerializeField] private bool _simulateFailure;
#endif

        public event Action<WeatherSnapshot> Changed;
        public WeatherSnapshot Current => _current ?? WeatherSnapshot.Pending(_placeName);

        private readonly IWeatherProvider _provider = new OpenMeteoWeatherProvider();
        private WeatherSnapshot _current;
        private WeatherSnapshot _result;
        private IEnumerator _request;
        private double _refreshAt;
        private (float Latitude, float Longitude, string Place) _lastLocation;

        private void OnEnable()
        {
            _refreshAt = 0d;
        }

        private void Update()
        {
            if (_request == null && Time.realtimeSinceStartupAsDouble >= _refreshAt)
                BeginRefresh();

            if (_request != null && !_request.MoveNext())
            {
                DisposeRequest();
                Publish(_result);
                _result = null;
            }
        }

        private void BeginRefresh()
        {
            var location = (_latitude, _longitude, _placeName);
            if (_lastLocation != location)
            {
                _current = WeatherSnapshot.Pending(_placeName);
                _lastLocation = location;
                Changed?.Invoke(_current);
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_simulateFailure)
            {
                Publish(null);
                return;
            }
#endif
            if (isActiveAndEnabled)
                _request = _provider.Fetch(_latitude, _longitude, _placeName, snapshot => _result = snapshot);
        }

        private void Publish(WeatherSnapshot snapshot)
        {
            _refreshAt = Time.realtimeSinceStartupAsDouble + Math.Max(0.1d, _refreshMinutes) * 60d;
            _current = snapshot ?? Current.AsOffline();
            Changed?.Invoke(_current);
        }

        private void DisposeRequest()
        {
            (_request as IDisposable)?.Dispose();
            _request = null;
        }

        private void OnDisable()
        {
            DisposeRequest();
            _result = null;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [ContextMenu("Force Refresh")]
        private void ForceRefresh()
        {
            if (!Application.isPlaying || !isActiveAndEnabled)
                return;

            DisposeRequest();
            _result = null;
            _refreshAt = 0d;
        }
#endif
    }
}
