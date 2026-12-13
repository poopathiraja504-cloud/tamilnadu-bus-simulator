using System.Collections.Generic;
using TamilNaduBusSimulator.Passengers;
using UnityEngine;

namespace TamilNaduBusSimulator.WorldData
{
    [CreateAssetMenu(
        fileName = "PassengerSpawnCatalog",
        menuName = "Tamil Nadu Bus Simulator/World Data/Passenger Spawn Catalog")]
    public sealed class PassengerSpawnCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<PassengerSpawnRecord> spawnRecords =
            new List<PassengerSpawnRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<PassengerSpawnRecord> SpawnRecords { get { return spawnRecords; } }

        public void AddIfMissing(PassengerSpawnRecord record)
        {
            if (record != null &&
                !spawnRecords.Exists(existing => existing != null && existing.id == record.id))
                spawnRecords.Add(record);
        }
    }
}
