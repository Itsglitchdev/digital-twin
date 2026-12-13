using System;

namespace DigitalTwin.Data
{
    internal sealed class ProductionSimulation
    {
        private const int UpdateSeconds = 15;
        private const int HistoryLength = 12;

        // The totals count fixed equipment visible in the scene, with one machine per named object.
        private readonly Zone[] _zones =
        {
            new Zone("cnc-machining", "CNC", new MachineStatusCounts(6, 1, 1, 0), 180, 168, 1060, 25.2f, 0.32f, 47),
            new Zone("assembly", "Assembly", new MachineStatusCounts(3, 1, 0, 0), 250, 232, 1460, 24.7f, 0.21f, 21),
            new Zone("storage-packing", "Storage & Packing", new MachineStatusCounts(3, 0, 0, 1), 120, 108, 680, 24.5f, 0.18f, 10),
            new Zone("dispatch-loading", "Dispatch", new MachineStatusCounts(0, 1, 0, 0), 0, 0, 0, 26.0f, 0.06f, 3),
            new Zone("quality-control", "Quality", new MachineStatusCounts(1, 0, 0, 0), 0, 0, 0, 23.1f, 0.07f, 5),
            new Zone("utilities", "Utilities", new MachineStatusCounts(2, 0, 0, 0), 0, 0, 0, 26.1f, 0.44f, 22),
            new Zone("office", "Office", default, 0, 0, 0, 23.5f, 0, 2)
        };

        private readonly Random _random = new Random();
        private FactoryProductionSnapshot _latest;
        private double _lastUpdate;
        private DateTime _day;

        // Returns a production snapshot for the elapsed time and calendar day.
        public FactoryProductionSnapshot GetSnapshot(double elapsed, DateTime day)
        {
            if (_latest != null && _day == day && elapsed - _lastUpdate < UpdateSeconds)
                return _latest;

            var snapshots = new ZoneProductionSnapshot[_zones.Length];
            bool newDay = _latest != null && _day != day;
            for (int i = 0; i < _zones.Length; i++)
            {
                Zone zone = _zones[i];
                if (_latest != null)
                    Advance(zone, elapsed - _lastUpdate, newDay);
                snapshots[i] = new ZoneProductionSnapshot(zone.Id, zone.Name, zone.Pieces, zone.Machines,
                    zone.Rate, Array.AsReadOnly((float[])zone.History.Clone()), zone.Temperature, zone.Vibration, zone.Power);
            }

            _lastUpdate = elapsed;
            _day = day;
            _latest = new FactoryProductionSnapshot(Array.AsReadOnly(snapshots), 4200, 550f);
            return _latest;
        }

        private void Advance(Zone zone, double elapsed, bool newDay)
        {
            if (newDay)
            {
                zone.Pieces = 0;
                zone.Carry = 0;
            }

            if (zone.NominalRate > 0)
            {
                if (!newDay)
                {
                    zone.Carry += zone.Rate * elapsed / 3600d;
                    int completed = (int)zone.Carry;
                    zone.Pieces += completed;
                    zone.Carry -= completed;
                }
                zone.Rate = Drift(zone.Rate, 2f, zone.NominalRate * 0.8f, zone.NominalRate);
            }

            zone.Temperature = Drift(zone.Temperature, 0.1f, zone.BaseTemperature - 1f, zone.BaseTemperature + 1f);
            zone.Power = Drift(zone.Power, 0.35f, zone.BasePower * 0.9f, zone.BasePower * 1.1f);
            if (zone.Machines.Total > 0)
            {
                zone.Vibration = Drift(zone.Vibration, 0.015f, zone.BaseVibration * 0.75f, zone.BaseVibration * 1.25f);
                if (_random.Next(12) == 0 && zone.Machines.Running + zone.Machines.Idle >= 2)
                {
                    var counts = zone.Machines;
                    int change = counts.Idle == 0 ? -1 : counts.Running == 1 ? 1 : _random.Next(2) * 2 - 1;
                    zone.Machines = new MachineStatusCounts(counts.Running + change, counts.Idle - change,
                        counts.Fault, counts.Offline);
                }
            }

            Array.Copy(zone.History, 1, zone.History, 0, HistoryLength - 1);
            zone.History[HistoryLength - 1] = zone.Rate;
        }

        private float Drift(float value, float step, float min, float max)
        {
            return Math.Max(min, Math.Min(max, value + (float)(_random.NextDouble() * 2 - 1) * step));
        }

        private sealed class Zone
        {
            public readonly string Id;
            public readonly string Name;
            public readonly float NominalRate;
            public readonly float BaseTemperature;
            public readonly float BaseVibration;
            public readonly float BasePower;
            public readonly float[] History = new float[HistoryLength];
            public MachineStatusCounts Machines;
            public int Pieces;
            public double Carry;
            public float Rate;
            public float Temperature;
            public float Vibration;
            public float Power;

            /// <summary>Initializes the simulation state and rate history for a zone.</summary>
            public Zone(string id, string name, MachineStatusCounts machines, float nominalRate, float rate,
                int pieces, float temperature, float vibration, float power)
            {
                Id = id;
                Name = name;
                Machines = machines;
                NominalRate = nominalRate;
                Rate = rate;
                Pieces = pieces;
                BaseTemperature = Temperature = temperature;
                BaseVibration = Vibration = vibration;
                BasePower = Power = power;
                for (int i = 0; i < History.Length; i++)
                    History[i] = rate * (0.96f + 0.04f * i / (History.Length - 1));
            }
        }
    }
}
