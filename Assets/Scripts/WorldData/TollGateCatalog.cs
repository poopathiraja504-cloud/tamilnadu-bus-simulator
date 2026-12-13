using System.Collections.Generic;
using UnityEngine;

namespace TamilNaduBusSimulator.WorldData
{
    [CreateAssetMenu(
        fileName = "TollGateCatalog",
        menuName = "Tamil Nadu Bus Simulator/World Data/Toll Gate Catalog")]
    public sealed class TollGateCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<TollGateRecord> tollGates = new List<TollGateRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<TollGateRecord> TollGates { get { return tollGates; } }

        public void AddIfMissing(TollGateRecord record)
        {
            if (record != null &&
                !tollGates.Exists(existing => existing != null && existing.id == record.id))
                tollGates.Add(record);
        }
    }
}
