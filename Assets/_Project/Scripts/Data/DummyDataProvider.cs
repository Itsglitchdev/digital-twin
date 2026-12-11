using System;
using System.Diagnostics;

namespace DigitalTwin.Data
{
    // Supplies simulated readings that change every three seconds
    public sealed class DummyDataProvider : IFactoryDataProvider
    {
        private const double UpdateIntervalSeconds = 3d;
        private const int Capacity = 100;

        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly Random _random = new Random();
        private double _nextUpdate = UpdateIntervalSeconds;
        private FactorySnapshot _snapshot = new FactorySnapshot(148, 42, Capacity, 24.6f, 52f, 640);

        public FactorySnapshot GetSnapshot()
        {
            double elapsed = _clock.Elapsed.TotalSeconds;
            if (elapsed < _nextUpdate)
                return _snapshot;

            _nextUpdate = elapsed + UpdateIntervalSeconds;
            _snapshot = new FactorySnapshot(
                footfallToday: _snapshot.FootfallToday + _random.Next(1, 4),
                occupants: Math.Max(36, Math.Min(48, _snapshot.Occupants + _random.Next(-2, 3))),
                occupancyCapacity: Capacity,
                temperatureCelsius: _random.Next(242, 251) / 10f,
                relativeHumidityPercent: _random.Next(50, 55),
                carbonDioxidePpm: _random.Next(610, 671));
            return _snapshot;
        }
    }
}
