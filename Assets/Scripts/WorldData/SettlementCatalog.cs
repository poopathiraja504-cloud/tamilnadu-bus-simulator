using System.Collections.Generic;
using UnityEngine;

namespace TamilNaduBusSimulator.WorldData
{
    [CreateAssetMenu(
        fileName = "SettlementCatalog",
        menuName = "Tamil Nadu Bus Simulator/World Data/Settlement Catalog")]
    public sealed class SettlementCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<SettlementRecord> settlements = new List<SettlementRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<SettlementRecord> Settlements { get { return settlements; } }

        public void AddIfMissing(SettlementRecord record)
        {
            if (record != null &&
                !settlements.Exists(existing => existing != null && existing.id == record.id))
                settlements.Add(record);
        }
    }
}
