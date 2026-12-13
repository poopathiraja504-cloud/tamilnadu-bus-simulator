using System.Collections.Generic;
using UnityEngine;

namespace TamilNaduBusSimulator.WorldData
{
    [CreateAssetMenu(
        fileName = "RoadClassCatalog",
        menuName = "Tamil Nadu Bus Simulator/World Data/Road Class Catalog")]
    public sealed class RoadClassCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<RoadClassRecord> roadClasses =
            new List<RoadClassRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<RoadClassRecord> RoadClasses { get { return roadClasses; } }

        public RoadClassRecord Find(string roadClassId)
        {
            return roadClasses.Find(record => record != null && record.id == roadClassId);
        }

        public void AddIfMissing(RoadClassRecord record)
        {
            if (record != null &&
                !roadClasses.Exists(existing => existing != null && existing.id == record.id))
                roadClasses.Add(record);
        }
    }
}
