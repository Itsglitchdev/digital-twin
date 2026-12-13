using System;
using System.Collections.Generic;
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
        private readonly ProductionSimulation _production = new ProductionSimulation();
        private readonly Dictionary<string, (double NextUpdate, ZoneSnapshot Snapshot)> _zones =
            new Dictionary<string, (double, ZoneSnapshot)>(StringComparer.Ordinal);
        private double _nextUpdate = UpdateIntervalSeconds;
        private FactorySnapshot _snapshot = new FactorySnapshot(148, 42, Capacity, 24.6f, 52f, 640);

        public FactoryProductionSnapshot GetProductionSnapshot()
        {
            return _production.GetSnapshot(_clock.Elapsed.TotalSeconds, DateTime.Today);
        }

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

        public ZoneSnapshot GetZoneSnapshot(string zoneId, int capacity)
        {
            if (string.IsNullOrWhiteSpace(zoneId))
                throw new ArgumentException("A zone ID is required.", nameof(zoneId));
            if (capacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(capacity));

            double elapsed = _clock.Elapsed.TotalSeconds;
            bool existing = _zones.TryGetValue(zoneId, out var cached) && cached.Snapshot.Capacity == capacity;
            if (existing && elapsed < cached.NextUpdate)
                return cached.Snapshot;

            int occupants = existing
                ? Math.Min(capacity, Math.Max(0, cached.Snapshot.Occupants + _random.Next(-2, 3)))
                : (int)Math.Round(capacity * (0.35 + 0.3 * _random.NextDouble()));

            var hourly = new int[ZoneSnapshot.HoursPerDay];
            if (existing)
            {
                for (int hour = 0; hour < hourly.Length; hour++)
                    hourly[hour] = cached.Snapshot.HourlyFootfall[hour];

                // Nudge the current hour while preserving the historical hours.
                hourly[DateTime.Now.Hour] += _random.Next(0, 3);
            }
            else
            {
                int peakHour = _random.Next(9, 16);
                for (int hour = 0; hour < hourly.Length; hour++)
                {
                    double shiftActivity = Math.Max(0.04, 1d - Math.Abs(hour - peakHour) / 7d);
                    hourly[hour] = (int)Math.Round(capacity * shiftActivity * (0.55 + 0.3 * _random.NextDouble()));
                }
            }

            var snapshot = new ZoneSnapshot(occupants, capacity, hourly);
            _zones[zoneId] = (elapsed + UpdateIntervalSeconds, snapshot);
            return snapshot;
        }
    }
}
