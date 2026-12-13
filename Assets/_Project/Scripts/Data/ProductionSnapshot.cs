using System.Collections.Generic;

namespace DigitalTwin.Data
{
    public readonly struct MachineStatusCounts
    {
        public int Running { get; }
        public int Idle { get; }
        public int Fault { get; }
        public int Offline { get; }
        public int Total => Running + Idle + Fault + Offline;

        public MachineStatusCounts(int running, int idle, int fault, int offline)
        {
            Running = running;
            Idle = idle;
            Fault = fault;
            Offline = offline;
        }

        public static MachineStatusCounts operator +(MachineStatusCounts a, MachineStatusCounts b)
        {
            return new MachineStatusCounts(a.Running + b.Running, a.Idle + b.Idle,
                a.Fault + b.Fault, a.Offline + b.Offline);
        }
    }

    public sealed class ZoneProductionSnapshot
    {
        public string ZoneId { get; }
        public string DisplayName { get; }
        public int PiecesToday { get; }
        public MachineStatusCounts Machines { get; }
        public float RatePerHour { get; }
        public IReadOnlyList<float> RateHistory { get; }
        public float TemperatureCelsius { get; }
        public float VibrationMmPerSecond { get; }
        public float PowerKilowatts { get; }

        public ZoneProductionSnapshot(string zoneId, string displayName, int piecesToday, MachineStatusCounts machines,
            float ratePerHour, IReadOnlyList<float> rateHistory, float temperature, float vibration, float power)
        {
            ZoneId = zoneId;
            DisplayName = displayName;
            PiecesToday = piecesToday;
            Machines = machines;
            RatePerHour = ratePerHour;
            RateHistory = rateHistory;
            TemperatureCelsius = temperature;
            VibrationMmPerSecond = vibration;
            PowerKilowatts = power;
        }
    }

    public sealed class FactoryProductionSnapshot
    {
        public IReadOnlyList<ZoneProductionSnapshot> Zones { get; }
        public int PiecesToday { get; }
        public int DailyTarget { get; }
        public float EfficiencyPercent { get; }
        public float PowerKilowatts { get; }
        public int ActiveAlerts => Machines.Fault;
        public MachineStatusCounts Machines { get; }

        public FactoryProductionSnapshot(IReadOnlyList<ZoneProductionSnapshot> zones, int dailyTarget,
            float nominalRatePerHour)
        {
            Zones = zones;
            DailyTarget = dailyTarget;
            float rate = 0;
            foreach (var zone in zones)
            {
                PiecesToday += zone.PiecesToday;
                Machines += zone.Machines;
                PowerKilowatts += zone.PowerKilowatts;
                rate += zone.RatePerHour;
            }
            EfficiencyPercent = nominalRatePerHour > 0 ? 100f * rate / nominalRatePerHour : 0f;
        }

        public ZoneProductionSnapshot GetZone(string id)
        {
            foreach (var zone in Zones)
                if (zone.ZoneId == id)
                    return zone;
            return null;
        }
    }
}
