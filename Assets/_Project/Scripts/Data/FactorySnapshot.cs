namespace DigitalTwin.Data
{
    // Stores a set of factory occupancy, footfall, and sensor readings.
    public readonly struct FactorySnapshot
    {
        public int FootfallToday { get; }
        public int Occupants { get; }
        public int OccupancyCapacity { get; }
        public float TemperatureCelsius { get; }
        public float RelativeHumidityPercent { get; }
        public int CarbonDioxidePpm { get; }

        public FactorySnapshot(
            int footfallToday,
            int occupants,
            int occupancyCapacity,
            float temperatureCelsius,
            float relativeHumidityPercent,
            int carbonDioxidePpm)
        {
            FootfallToday = footfallToday;
            Occupants = occupants;
            OccupancyCapacity = occupancyCapacity;
            TemperatureCelsius = temperatureCelsius;
            RelativeHumidityPercent = relativeHumidityPercent;
            CarbonDioxidePpm = carbonDioxidePpm;
        }
    }
}
