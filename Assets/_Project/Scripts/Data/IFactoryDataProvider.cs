namespace DigitalTwin.Data
{
    public interface IFactoryDataProvider
    {
        FactorySnapshot GetSnapshot();
        ZoneSnapshot GetZoneSnapshot(string zoneId, int capacity);
    }
}
