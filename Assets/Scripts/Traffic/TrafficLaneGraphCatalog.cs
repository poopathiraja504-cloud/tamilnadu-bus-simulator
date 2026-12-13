using System;
using System.Collections.Generic;
using UnityEngine;

namespace TamilNaduBusSimulator.Traffic
{
    [Serializable]
    public sealed class TrafficLaneGraphRecord
    {
        public string id;
        public string districtId;
        public string routeId;
        [Min(2)] public int requiredWaypointCount = 2;
        public bool hasJunctionLogic;
        public bool hasSignalAssignments;
        public bool hasOvertakeLane;
        public bool hasTollInteraction;
        public bool hasRailwayCrossing;
        public bool validated;
    }

    [CreateAssetMenu(
        fileName = "TrafficLaneGraphCatalog",
        menuName = "Tamil Nadu Bus Simulator/Traffic/Lane Graph Catalog")]
    public sealed class TrafficLaneGraphCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<TrafficLaneGraphRecord> records =
            new List<TrafficLaneGraphRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<TrafficLaneGraphRecord> Records
        {
            get { return records; }
        }

        public void AddIfMissing(TrafficLaneGraphRecord record)
        {
            if (record == null ||
                string.IsNullOrWhiteSpace(record.id))
                throw new ArgumentException("Lane graph records require an ID.",
                    nameof(record));
            if (!records.Exists(item =>
                item != null && item.id == record.id))
                records.Add(record);
        }

        public void Validate()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (TrafficLaneGraphRecord record in records)
            {
                if (record == null ||
                    string.IsNullOrWhiteSpace(record.id) ||
                    string.IsNullOrWhiteSpace(record.districtId) ||
                    string.IsNullOrWhiteSpace(record.routeId) ||
                    record.requiredWaypointCount < 2 ||
                    !ids.Add(record.id))
                    throw new InvalidOperationException(
                        "Traffic lane graph catalog contains missing or duplicate data.");
            }
        }
    }
}
