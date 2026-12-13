using System.Collections.Generic;
using UnityEngine;

namespace TamilNaduBusSimulator.WorldData
{
    [CreateAssetMenu(
        fileName = "RoadHazardCatalog",
        menuName = "Tamil Nadu Bus Simulator/World Data/Road Hazard Catalog")]
    public sealed class RoadHazardCatalog : ScriptableObject
    {
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private List<RoadHazardRecord> hazards = new List<RoadHazardRecord>();

        public int SchemaVersion { get { return schemaVersion; } }
        public IReadOnlyList<RoadHazardRecord> Hazards { get { return hazards; } }
    }
}
