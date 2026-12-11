using System;
using System.Collections.Generic;

namespace DigitalTwin.Data
{
    public sealed class ZoneSnapshot
    {
        public const int HoursPerDay = 24;
        public int Occupants { get; }
        public int Capacity { get; }
        public IReadOnlyList<int> HourlyFootfall { get; }

        public ZoneSnapshot(int occupants, int capacity, int[] hourlyFootfall)
        {
            if (hourlyFootfall == null || hourlyFootfall.Length != HoursPerDay)
                throw new ArgumentException("Supply 24 hourly counts starting at midnight.", nameof(hourlyFootfall));

            Occupants = occupants;
            Capacity = capacity;
            HourlyFootfall = Array.AsReadOnly((int[])hourlyFootfall.Clone());
        }
    }
}
