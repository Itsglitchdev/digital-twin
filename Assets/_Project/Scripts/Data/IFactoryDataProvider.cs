namespace DigitalTwin.Data
{
    public interface IFactoryDataProvider
    {
        FactorySnapshot GetSnapshot();
        FactoryProductionSnapshot GetProductionSnapshot();
        ZoneSnapshot GetZoneSnapshot(string zoneId, int capacity);
    }
}
