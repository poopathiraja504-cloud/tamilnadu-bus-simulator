using System.Collections.Generic;
using UnityEngine;

namespace TamilNaduBusSimulator.WorldData
{
    [CreateAssetMenu(
        fileName = "VillageCatalog",
        menuName = "Tamil Nadu Bus Simulator/World Data/Village Catalog")]
    public sealed class VillageCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<SettlementRecord> villages = new List<SettlementRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<SettlementRecord> Villages { get { return villages; } }

        public void AddIfMissing(SettlementRecord record)
        {
            if (record != null &&
                !villages.Exists(existing => existing != null && existing.id == record.id))
                villages.Add(record);
        }
    }
}
