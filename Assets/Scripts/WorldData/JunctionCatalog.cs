using System.Collections.Generic;
using UnityEngine;

namespace TamilNaduBusSimulator.WorldData
{
    [CreateAssetMenu(
        fileName = "JunctionCatalog",
        menuName = "Tamil Nadu Bus Simulator/World Data/Junction Catalog")]
    public sealed class JunctionCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<JunctionRecord> junctions =
            new List<JunctionRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<JunctionRecord> Junctions { get { return junctions; } }

        public JunctionRecord Find(string junctionId)
        {
            return junctions.Find(record => record != null && record.id == junctionId);
        }

        public void AddOrReplace(JunctionRecord record)
        {
            if (record == null)
                return;

            int index = junctions.FindIndex(existing => existing != null && existing.id == record.id);
            if (index < 0)
                junctions.Add(record);
            else
                junctions[index] = record;
        }
    }
}
