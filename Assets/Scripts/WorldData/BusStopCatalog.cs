using System.Collections.Generic;
using UnityEngine;

namespace TamilNaduBusSimulator.WorldData
{
    [CreateAssetMenu(
        fileName = "BusStopCatalog",
        menuName = "Tamil Nadu Bus Simulator/World Data/Bus Stop Catalog")]
    public sealed class BusStopCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<BusStopRecord> busStops = new List<BusStopRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<BusStopRecord> BusStops { get { return busStops; } }

        public void AddIfMissing(BusStopRecord record)
        {
            if (record != null &&
                !busStops.Exists(existing => existing != null && existing.id == record.id))
                busStops.Add(record);
        }
    }
}
