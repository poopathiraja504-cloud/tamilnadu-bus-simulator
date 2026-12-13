using System.Collections.Generic;
using UnityEngine;

namespace TamilNaduBusSimulator.WorldData
{
    [CreateAssetMenu(
        fileName = "BusStandCatalog",
        menuName = "Tamil Nadu Bus Simulator/World Data/Bus Stand Catalog")]
    public sealed class BusStandCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<BusStandRecord> busStands = new List<BusStandRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<BusStandRecord> BusStands { get { return busStands; } }

        public void AddIfMissing(BusStandRecord record)
        {
            if (record != null &&
                !busStands.Exists(existing => existing != null && existing.id == record.id))
                busStands.Add(record);
        }
    }
}
