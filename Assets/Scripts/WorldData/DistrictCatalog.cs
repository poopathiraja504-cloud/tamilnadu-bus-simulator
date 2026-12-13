using System.Collections.Generic;
using UnityEngine;

namespace TamilNaduBusSimulator.WorldData
{
    [CreateAssetMenu(
        fileName = "DistrictCatalog",
        menuName = "Tamil Nadu Bus Simulator/World Data/District Catalog")]
    public sealed class DistrictCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<DistrictRecord> districts = new List<DistrictRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<DistrictRecord> Districts { get { return districts; } }

        public DistrictRecord Find(string districtId)
        {
            return districts.Find(record => record != null && record.id == districtId);
        }

        public void AddIfMissing(DistrictRecord record)
        {
            if (record != null && Find(record.id) == null)
                districts.Add(record);
        }
    }
}
