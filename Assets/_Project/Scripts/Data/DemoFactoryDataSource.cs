using UnityEngine;

namespace DigitalTwin.Data
{
    // Exposes the simulated factory provider as an Inspector-assigned component.
    [DisallowMultipleComponent]
    public sealed class DemoFactoryDataSource : MonoBehaviour, IFactoryDataProvider
    {
        private readonly DummyDataProvider _provider = new DummyDataProvider();

        public FactorySnapshot GetSnapshot()
        {
            return _provider.GetSnapshot();
        }

        public ZoneSnapshot GetZoneSnapshot(string zoneId, int capacity)
        {
            return _provider.GetZoneSnapshot(zoneId, capacity);
        }

        public FactoryProductionSnapshot GetProductionSnapshot()
        {
            return _provider.GetProductionSnapshot();
        }
    }
}
